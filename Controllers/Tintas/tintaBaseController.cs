using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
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

        private readonly base_nuevaContext _context;

        public tintaBaseController(base_nuevaContext context)
        {
            _context = context;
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
