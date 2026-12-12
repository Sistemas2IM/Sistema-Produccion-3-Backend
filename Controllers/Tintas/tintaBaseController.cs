using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sap.Data.Hana;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaBaseController : ControllerBase
    {
        private const int MaxItemCodeSap = 50;
        private const int MaxDescripcion = 200;
        private const int MaxMarca = 100;
        private const int MaxUnidadSap = 50;
        private const decimal MaxFactorGramos = 999999999.999m;
        private const int MinBuscarSap = 3;

        // Artículos no congelados del grupo de tintas; ? 1 = grupo, ? 2 y 3 = texto a buscar
        private const string ConsultaArticulosSap = @"
            SELECT T0.""ItemCode"", T0.""ItemName"", T0.""InvntryUom""
            FROM ""OITM"" T0
            WHERE T0.""ItmsGrpCod"" = ?
              AND T0.""frozenFor"" = 'N'
              AND (UPPER(T0.""ItemCode"") LIKE ? ESCAPE '\' OR UPPER(T0.""ItemName"") LIKE ? ESCAPE '\')
            ORDER BY UPPER(T0.""ItemName""), T0.""ItemCode""";

        // Artículos por lote de TamanoLoteSap; {0} = marcadores de almacenes, {1} = marcadores de artículos
        private const int TamanoLoteSap = 200;
        private const string ConsultaExistenciaSap = @"
            SELECT I.""ItemCode"", I.""InvntryUom"", W.""WhsCode"", W.""OnHand""
            FROM ""OITM"" I
            LEFT JOIN ""OITW"" W ON W.""ItemCode"" = I.""ItemCode"" AND W.""WhsCode"" IN ({0})
            WHERE I.""ItemCode"" IN ({1})";

        private readonly base_nuevaContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<tintaBaseController> _logger;

        public tintaBaseController(base_nuevaContext context, IConfiguration configuration, ILogger<tintaBaseController> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        // GET api/tintaBase/get?soloActivas=true
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaBaseDto>>> GetTintaBase([FromQuery] bool soloActivas = true)
        {
            var tintas = _context.tintaBase.AsNoTracking();

            if (soloActivas)
            {
                tintas = tintas.Where(t => t.activo);
            }

            var existencias = _context.vw_existenciaTinta.Where(e => e.tipoExistencia == "Base");

            // Una tinta sin movimientos no aparece en la vista: existencia 0
            var resultado = await (
                from t in tintas
                join e in existencias on (int?)t.idTintaBase equals e.idExistencia into ex
                from e in ex.DefaultIfEmpty()
                orderby t.descripcion
                select new TintaBaseDto
                {
                    idTintaBase = t.idTintaBase,
                    itemCodeSap = t.itemCodeSap,
                    descripcion = t.descripcion,
                    marca = t.marca,
                    unidadSap = t.unidadSap,
                    factorGramos = t.factorGramos,
                    activo = t.activo,
                    existenciaGramos = e.existenciaGramos ?? 0,
                    ultimoMovimiento = e.ultimoMovimiento
                })
                .ToListAsync();

            return Ok(resultado);
        }

        // GET api/tintaBase/get/sap/articulos?buscar=reflex&soloNoRegistrados=true
        [HttpGet("get/sap/articulos")]
        public async Task<ActionResult<IEnumerable<SapArticuloTintaDto>>> GetArticulosSap([FromQuery] string? buscar, [FromQuery] bool soloNoRegistrados = true, CancellationToken ct = default)
        {
            var texto = TintaHelper.Limpiar(buscar);
            if (texto == null || texto.Length < MinBuscarSap)
            {
                return BadRequest(new { mensaje = $"buscar es requerido y debe tener al menos {MinBuscarSap} caracteres" });
            }

            var grupo = _configuration.GetValue<int?>("Tintas:GrupoArticulosSap");
            if (grupo == null)
            {
                _logger.LogError("Falta la configuración Tintas:GrupoArticulosSap.");
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "Falta configurar el grupo de artículos de tintas en SAP" });
            }

            // Se escapan los comodines para que % y _ se busquen como texto
            var patron = "%" + texto.ToUpperInvariant().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_") + "%";

            var articulos = new List<SapArticuloTintaDto>();
            try
            {
                using var cn = new HanaConnection(_configuration.GetConnectionString("SapHanaConnection"));
                await cn.OpenAsync(ct);
                using var cmd = new HanaCommand(ConsultaArticulosSap, cn);
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = grupo.Value });
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = patron });
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = patron });

                using var r = await cmd.ExecuteReaderAsync(ct);
                while (await r.ReadAsync(ct))
                {
                    articulos.Add(new SapArticuloTintaDto
                    {
                        itemCode = Convert.ToString(r["ItemCode"])!,
                        itemName = r["ItemName"] is DBNull ? null : Convert.ToString(r["ItemName"]),
                        unidadInventario = r["InvntryUom"] is DBNull ? null : Convert.ToString(r["InvntryUom"])
                    });
                }
            }
            catch (HanaException ex)
            {
                _logger.LogError(ex, "Error al buscar artículos de tintas en SAP con '{Buscar}'", texto);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { mensaje = "No se pudo consultar SAP, intente de nuevo" });
            }

            if (soloNoRegistrados && articulos.Count > 0)
            {
                // tintaBase está en SQL Server, así que se descartan aquí los ya registrados
                var codigos = articulos.Select(a => a.itemCode).ToList();
                var registrados = (await _context.tintaBase
                        .AsNoTracking()
                        .Where(t => codigos.Contains(t.itemCodeSap))
                        .Select(t => t.itemCodeSap)
                        .ToListAsync(ct))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                articulos = articulos.Where(a => !registrados.Contains(a.itemCode)).ToList();
            }

            return Ok(articulos);
        }

        // GET api/tintaBase/get/sap/existencia?itemCodes=1400300031&itemCodes=1400300060
        [HttpGet("get/sap/existencia")]
        public async Task<ActionResult<IEnumerable<SapExistenciaTintaDto>>> GetExistenciaSap([FromQuery] List<string>? itemCodes, CancellationToken ct = default)
        {
            var almacenes = (_configuration.GetSection("Tintas:AlmacenesSap").Get<string[]>() ?? Array.Empty<string>())
                .Select(TintaHelper.Limpiar)
                .OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (almacenes.Count == 0)
            {
                _logger.LogError("Falta la configuración Tintas:AlmacenesSap.");
                return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Falta configurar los almacenes de tintas en SAP");
            }

            // Sin lista se consultan todas las tintas base activas
            var codigos = itemCodes is { Count: > 0 }
                ? itemCodes.Select(TintaHelper.Limpiar).OfType<string>().ToList()
                : await _context.tintaBase
                    .AsNoTracking()
                    .Where(t => t.activo)
                    .Select(t => t.itemCodeSap)
                    .ToListAsync(ct);
            codigos = codigos.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            if (codigos.Count == 0)
            {
                return Ok(new List<SapExistenciaTintaDto>());
            }

            var existencias = new Dictionary<string, SapExistenciaTintaDto>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var cn = new HanaConnection(_configuration.GetConnectionString("SapHanaConnection"));
                await cn.OpenAsync(ct);

                foreach (var lote in codigos.Chunk(TamanoLoteSap))
                {
                    var consulta = string.Format(ConsultaExistenciaSap,
                        string.Join(",", almacenes.Select(_ => "?")),
                        string.Join(",", lote.Select(_ => "?")));
                    using var cmd = new HanaCommand(consulta, cn);
                    foreach (var almacen in almacenes)
                    {
                        cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = almacen });
                    }
                    foreach (var codigo in lote)
                    {
                        cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = codigo });
                    }

                    using var r = await cmd.ExecuteReaderAsync(ct);
                    while (await r.ReadAsync(ct))
                    {
                        var itemCode = Convert.ToString(r["ItemCode"])!;
                        if (!existencias.TryGetValue(itemCode, out var existencia))
                        {
                            existencia = new SapExistenciaTintaDto
                            {
                                itemCode = itemCode,
                                unidadSap = r["InvntryUom"] is DBNull ? null : Convert.ToString(r["InvntryUom"])
                            };
                            existencias.Add(itemCode, existencia);
                        }

                        // Se omiten los almacenes en 0 (y los artículos sin fila en OITW)
                        var cantidad = r["OnHand"] is DBNull ? 0m : Convert.ToDecimal(r["OnHand"]);
                        if (cantidad != 0)
                        {
                            existencia.porAlmacen.Add(new SapExistenciaAlmacenDto
                            {
                                almacen = Convert.ToString(r["WhsCode"])!,
                                existencia = cantidad
                            });
                            existencia.existenciaTotal += cantidad;
                        }
                    }
                }
            }
            catch (HanaException ex)
            {
                _logger.LogError(ex, "Error al consultar la existencia de tintas en SAP");
                return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "No se pudo consultar la existencia en SAP");
            }

            // Mismo orden en que se pidieron; los códigos que no existen en SAP no se devuelven
            var resultado = codigos
                .Where(existencias.ContainsKey)
                .Select(c => existencias[c])
                .ToList();
            foreach (var existencia in resultado)
            {
                existencia.porAlmacen = existencia.porAlmacen
                    .OrderBy(a => almacenes.FindIndex(x => x.Equals(a.almacen, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }

            return Ok(resultado);
        }

        // POST api/tintaBase/post
        [HttpPost("post")]
        public async Task<IActionResult> PostTintaBase(AddTintaBaseDto dto)
        {
            var itemCodeSap = TintaHelper.Limpiar(dto.itemCodeSap);
            var descripcion = TintaHelper.Limpiar(dto.descripcion);
            var marca = TintaHelper.Limpiar(dto.marca);
            var unidadSap = TintaHelper.Limpiar(dto.unidadSap);

            if (itemCodeSap == null)
            {
                return BadRequest(new { mensaje = "itemCodeSap es requerido" });
            }
            if (itemCodeSap.Length > MaxItemCodeSap)
            {
                return BadRequest(new { mensaje = $"itemCodeSap no puede exceder {MaxItemCodeSap} caracteres" });
            }
            if (descripcion == null)
            {
                return BadRequest(new { mensaje = "descripcion es requerida" });
            }
            if (descripcion.Length > MaxDescripcion)
            {
                return BadRequest(new { mensaje = $"descripcion no puede exceder {MaxDescripcion} caracteres" });
            }
            if (marca?.Length > MaxMarca)
            {
                return BadRequest(new { mensaje = $"marca no puede exceder {MaxMarca} caracteres" });
            }
            if (unidadSap == null)
            {
                return BadRequest(new { mensaje = "unidadSap es requerida" });
            }
            if (unidadSap.Length > MaxUnidadSap)
            {
                return BadRequest(new { mensaje = $"unidadSap no puede exceder {MaxUnidadSap} caracteres" });
            }
            var errorFactor = ValidarFactorGramos(dto.factorGramos);
            if (errorFactor != null)
            {
                return BadRequest(new { mensaje = errorFactor });
            }

            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }

            if (await _context.tintaBase.AnyAsync(t => t.itemCodeSap == itemCodeSap))
            {
                return Conflict(new { mensaje = $"El artículo {itemCodeSap} ya está registrado como tinta base" });
            }

            var tinta = new tintaBase
            {
                itemCodeSap = itemCodeSap,
                descripcion = descripcion,
                marca = marca,
                unidadSap = unidadSap,
                factorGramos = dto.factorGramos,
                activo = true,
                registradoPor = usuario,
                fechaRegistro = DateTime.Now
            };

            _context.tintaBase.Add(tinta);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // Respaldo del índice único ITEM_TINTA_BASE_UQ si otro usuario la registró al mismo tiempo
                return Conflict(new { mensaje = $"El artículo {itemCodeSap} ya está registrado como tinta base" });
            }

            return StatusCode(StatusCodes.Status201Created, new { idTintaBase = tinta.idTintaBase, message = "Tinta base registrada." });
        }

        // PUT api/tintaBase/put/5
        [HttpPut("put/{id}")]
        public async Task<IActionResult> PutTintaBase(int id, UpdateTintaBaseDto dto)
        {
            var marca = TintaHelper.Limpiar(dto.marca);
            if (marca?.Length > MaxMarca)
            {
                return BadRequest(new { mensaje = $"marca no puede exceder {MaxMarca} caracteres" });
            }
            var errorFactor = ValidarFactorGramos(dto.factorGramos);
            if (errorFactor != null)
            {
                return BadRequest(new { mensaje = errorFactor });
            }
            if (dto.activo is not bool activo)
            {
                return BadRequest(new { mensaje = "activo es requerido" });
            }

            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }

            var tinta = await _context.tintaBase.FirstOrDefaultAsync(t => t.idTintaBase == id);
            if (tinta == null)
            {
                return NotFound(new { mensaje = $"No se encontró la tinta base con el id {id}" });
            }

            // La existencia se guarda en gramos, así que cambiar el factor no la altera
            tinta.marca = marca;
            tinta.factorGramos = dto.factorGramos;
            tinta.activo = activo;
            tinta.actualizadoPor = usuario;
            tinta.fechaActualizacion = DateTime.Now;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        private static string? ValidarFactorGramos(decimal factorGramos)
        {
            if (factorGramos <= 0)
            {
                return "factorGramos debe ser mayor a 0";
            }
            // La columna es numeric(12, 3)
            if (factorGramos > MaxFactorGramos)
            {
                return $"factorGramos no puede ser mayor a {MaxFactorGramos}";
            }
            if (decimal.Round(factorGramos, 3) != factorGramos)
            {
                return "factorGramos admite como máximo 3 decimales";
            }

            return null;
        }
    }
}
