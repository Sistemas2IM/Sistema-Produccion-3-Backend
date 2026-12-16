using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaSobranteController : ControllerBase
    {
        private const string TipoExistenciaSobrante = "Sobrante";
        private const string MensajeDatosInvalidos = "Hay datos inválidos en la solicitud";
        private const int MaxUbicacion = 60;

        private readonly base_nuevaContext _context;

        public tintaSobranteController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaSobrante/get?idColor=22&soloConExistencia=true&idRequerimientoReserva=106
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaSobranteDto>>> GetTintaSobrante(
            [FromQuery] int? idColor,
            [FromQuery] int? idRequerimientoReserva,
            [FromQuery] bool soloConExistencia = true)
        {
            var sobrantes = _context.tintaSobrante.AsNoTracking();

            if (idColor is int color)
            {
                sobrantes = sobrantes.Where(s => s.idColor == color);
            }
            if (idRequerimientoReserva is int reserva)
            {
                sobrantes = sobrantes.Where(s => s.idRequerimientoReserva == reserva);
            }

            var existencias = _context.vw_existenciaTinta.Where(e => e.tipoExistencia == TipoExistenciaSobrante);

            // Existencia y último movimiento desde vw_existenciaTinta; un sobrante sin movimientos queda en 0
            var conExistencia = from s in sobrantes
                                join e in existencias on (int?)s.idSobrante equals e.idExistencia into ex
                                from e in ex.DefaultIfEmpty()
                                select new { s, existencia = e.existenciaGramos ?? 0, e.ultimoMovimiento };

            if (soloConExistencia)
            {
                conExistencia = conExistencia.Where(x => x.existencia > 0);
            }

            var resultado = await conExistencia
                .OrderByDescending(x => x.s.fechaOrigen)
                .ThenByDescending(x => x.s.idSobrante)
                .Select(x => new TintaSobranteDto
                {
                    idSobrante = x.s.idSobrante,
                    codigo = x.s.codigo,
                    color = new TintaRequerimientoColorDto
                    {
                        idColor = x.s.idColor,
                        codigo = x.s.idColorNavigation.codigo,
                        hexadecimal = x.s.idColorNavigation.hexadecimal
                    },
                    idRecetaVersion = x.s.idRecetaVersion,
                    codigoReceta = x.s.idRecetaVersionNavigation.idRecetaNavigation.codigo,
                    numeroVersion = x.s.idRecetaVersion == null ? null : x.s.idRecetaVersionNavigation.numero,
                    idMaterial = x.s.idMaterial,
                    nombreMaterial = x.s.idMaterialNavigation.nombreMaterial,
                    idLoteOrigen = x.s.idLoteOrigen,
                    codigoLoteOrigen = x.s.idLoteOrigenNavigation.codigo,
                    idRequerimientoOrigen = x.s.idRequerimientoOrigen,
                    oFOrigen = x.s.idRequerimientoOrigen == null ? null : x.s.idRequerimientoOrigenNavigation.oF,
                    idRequerimientoReserva = x.s.idRequerimientoReserva,
                    oFReserva = x.s.idRequerimientoReserva == null ? null : x.s.idRequerimientoReservaNavigation.oF,
                    ubicacion = x.s.ubicacion,
                    cieL = x.s.cieL,
                    cieA = x.s.cieA,
                    cieB = x.s.cieB,
                    fechaOrigen = x.s.fechaOrigen,
                    fechaVencimiento = x.s.fechaVencimiento,
                    existenciaGramos = x.existencia,
                    ultimoMovimiento = x.ultimoMovimiento
                })
                .ToListAsync();

            return Ok(resultado);
        }

        // PUT api/tintaSobrante/put/27/reserva
        [HttpPut("put/{id:int}/reserva")]
        public async Task<ActionResult<TintaRequerimientoDetalleDto>> PutReserva(int id, ReservaTintaSobranteDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }
            if (dto.idRequerimiento is not int idRequerimiento)
            {
                return BadRequest(new { mensaje = "idRequerimiento es requerido" });
            }
            if (!await _context.tintaSobrante.AnyAsync(s => s.idSobrante == id))
            {
                return NotFound(new { mensaje = $"No se encontró el sobrante con el id {id}" });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            var eventos = dto.eventos ?? new List<TintaRequerimientoEventoDto>();
            if (eventos.Count == 0)
            {
                errores.Add("eventos debe tener al menos un elemento");
            }
            var estadosRequerimiento = await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteRequerimiento);
            await TintaHelper.ValidarEventosAsync(_context, eventos, idRequerimiento, estadosRequerimiento, errores);
            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Bloqueos: requerimiento de los eventos (mismo orden que las demás acciones) y luego el sobrante
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var requerimiento = await TintaHelper.BloquearRequerimientoAsync(_context, idRequerimiento);
            if (requerimiento == null)
            {
                return NotFound(new { mensaje = $"No se encontró el requerimiento con el id {idRequerimiento}" });
            }
            if (requerimiento.archivado)
            {
                return Conflict(new { mensaje = "El requerimiento está archivado" });
            }

            var sobrante = await _context.tintaSobrante
                .FromSqlInterpolated($"SELECT * FROM tintaSobrante WITH (UPDLOCK, HOLDLOCK) WHERE idSobrante = {id}")
                .FirstAsync();

            // Evita que dos OF tomen el mismo sobrante
            if (sobrante.idRequerimientoReserva != dto.idRequerimientoReservaEsperado)
            {
                return Conflict(new
                {
                    mensaje = "La reserva del sobrante cambió; actualice e intente de nuevo",
                    idRequerimientoReservaActual = sobrante.idRequerimientoReserva
                });
            }

            if (dto.idRequerimientoReserva is int idReserva)
            {
                // El requerimiento que reserva debe existir, no estar archivado y ser del mismo color
                var reserva = idReserva == idRequerimiento
                    ? new { requerimiento.idColor, requerimiento.archivado }
                    : await _context.tintaRequerimiento
                        .Where(r => r.idRequerimiento == idReserva)
                        .Select(r => new { r.idColor, r.archivado })
                        .FirstOrDefaultAsync();
                if (reserva == null || reserva.archivado)
                {
                    return BadRequest(new { mensaje = MensajeDatosInvalidos, errores = new[] { $"idRequerimientoReserva {idReserva} no existe o está archivado" } });
                }
                if (reserva.idColor != sobrante.idColor)
                {
                    return BadRequest(new { mensaje = MensajeDatosInvalidos, errores = new[] { "El sobrante es de otro color que el requerimiento" } });
                }

                var existencia = await _context.vw_existenciaTinta
                    .Where(e => e.tipoExistencia == TipoExistenciaSobrante && e.idExistencia == id)
                    .Select(e => e.existenciaGramos)
                    .FirstOrDefaultAsync() ?? 0;
                if (existencia <= 0)
                {
                    return Conflict(new { mensaje = $"El sobrante {sobrante.codigo} no tiene existencia" });
                }
            }

            // 3. Reserva y eventos
            var ahora = DateTime.Now;
            sobrante.idRequerimientoReserva = dto.idRequerimientoReserva;
            sobrante.actualizadoPor = usuario;
            sobrante.fechaActualizacion = ahora;

            TintaHelper.RegistrarTransicion(_context, requerimiento, null, eventos, usuario, ahora);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaRequerimientoDetalle.ObtenerAsync(_context, idRequerimiento));
        }

        // POST api/tintaSobrante/post/27/desecho
        [HttpPost("post/{id:int}/desecho")]
        public async Task<IActionResult> PostDesecho(int id, DesechoTintaSobranteDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }
            if (!await _context.tintaSobrante.AnyAsync(s => s.idSobrante == id))
            {
                return NotFound(new { mensaje = $"No se encontró el sobrante con el id {id}" });
            }

            // Se valida como cualquier movimiento: signo negativo, motivo de desecho activo y largo del motivo
            var movimiento = new TintaMovimientoDto
            {
                tipoMovimiento = TintaMovimientos.Desecho,
                idSobrante = id,
                cantidad = dto.cantidad,
                idMotivoDesecho = dto.idMotivoDesecho,
                motivo = dto.motivo
            };
            var movimientos = new List<TintaMovimientoDto> { movimiento };
            var errores = new List<string>();
            await TintaMovimientos.ValidarAsync(_context, movimientos, new TintaMovimientos.Referencias(), errores);
            if (errores.Count > 0)
            {
                // Los mensajes vienen como "movimientos[0].campo"; aquí los campos van sueltos en el cuerpo
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores = errores.Select(e => e.Replace("movimientos[0].", "").Replace("movimientos: ", "")) });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var sinExistencia = await TintaMovimientos.VerificarExistenciaAsync(_context, movimientos);
            if (sinExistencia != null)
            {
                return Conflict(sinExistencia);
            }

            var ahora = DateTime.Now;
            var registro = TintaMovimientos.Crear(movimiento, null, usuario, ahora, new TintaMovimientos.Destinos());
            _context.tintaMovimiento.Add(registro);

            if (dto.quitarReserva == true)
            {
                var sobrante = await _context.tintaSobrante.FirstAsync(s => s.idSobrante == id);
                sobrante.idRequerimientoReserva = null;
                sobrante.actualizadoPor = usuario;
                sobrante.fechaActualizacion = ahora;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return StatusCode(StatusCodes.Status201Created, new { idMovimiento = registro.idMovimiento, message = "Desecho registrado." });
        }

        // PUT api/tintaSobrante/put/27
        [HttpPut("put/{id:int}")]
        public async Task<IActionResult> PutTintaSobrante(int id, UpdateTintaSobranteDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }

            var errores = new List<string>();
            var ubicacion = TintaHelper.Limpiar(dto.ubicacion);
            if (ubicacion == null) errores.Add("ubicacion es requerida");
            else if (ubicacion.Length > MaxUbicacion) errores.Add($"ubicacion no puede exceder {MaxUbicacion} caracteres");
            // Rangos de CK_TINTA_SOBRANTE_LAB
            if (dto.cieL is < 0 or > 100) errores.Add("cieL debe estar entre 0 y 100");
            if (dto.cieA is < -128 or > 127) errores.Add("cieA debe estar entre -128 y 127");
            if (dto.cieB is < -128 or > 127) errores.Add("cieB debe estar entre -128 y 127");
            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            var sobrante = await _context.tintaSobrante.FirstOrDefaultAsync(s => s.idSobrante == id);
            if (sobrante == null)
            {
                return NotFound(new { mensaje = $"No se encontró el sobrante con el id {id}" });
            }

            // Actualización completa de los cinco campos (null vacía vencimiento y medición)
            sobrante.ubicacion = ubicacion!;
            sobrante.fechaVencimiento = dto.fechaVencimiento;
            sobrante.cieL = dto.cieL;
            sobrante.cieA = dto.cieA;
            sobrante.cieB = dto.cieB;
            sobrante.actualizadoPor = usuario;
            sobrante.fechaActualizacion = DateTime.Now;

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
