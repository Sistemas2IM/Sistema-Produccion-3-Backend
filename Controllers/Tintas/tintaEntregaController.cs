using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaEntregaController : ControllerBase
    {
        private const string MensajeDatosInvalidos = "Hay datos inválidos en la solicitud";
        private const decimal MaxGramos = 1_000_000_000;

        private readonly base_nuevaContext _context;

        public tintaEntregaController(base_nuevaContext context)
        {
            _context = context;
        }

        // POST api/tintaEntrega/post
        [HttpPost("post")]
        public async Task<ActionResult<TintaRequerimientoDetalleDto>> PostTintaEntrega(AddTintaEntregaDto dto)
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
            if (dto.idEstadoRequerimientoEsperado is not int idEstadoEsperado)
            {
                return BadRequest(new { mensaje = "idEstadoRequerimientoEsperado es requerido" });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            var eventos = dto.eventos ?? new List<TintaRequerimientoEventoDto>();

            if (dto.idLote is not int idLote)
            {
                errores.Add("idLote es requerido");
            }
            else if (!await _context.tintaLote.AnyAsync(l => l.idLote == idLote))
            {
                errores.Add($"el lote {idLote} no existe");
            }
            if (dto.cantidad is not decimal cantidad || cantidad <= 0 || cantidad >= MaxGramos)
            {
                errores.Add("cantidad debe ser mayor a 0");
            }
            if (dto.idMaquina is int idMaquina && !await _context.maquinas.AnyAsync(m => m.idMaquina == idMaquina))
            {
                errores.Add($"la máquina {idMaquina} no existe");
            }

            var estadosRequerimiento = await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteRequerimiento);
            TintaHelper.ValidarEstadoNuevo(dto.idEstadoRequerimientoNuevo, estadosRequerimiento, "idEstadoRequerimientoNuevo", errores);
            await TintaHelper.ValidarEventosAsync(_context, eventos, idRequerimiento, estadosRequerimiento, errores);

            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Con el requerimiento bloqueado: estado esperado y número correlativo de la entrega
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var (requerimiento, rechazo) = await TintaHelper.BloquearYValidarRequerimientoAsync(_context, idRequerimiento, idEstadoEsperado);
            if (rechazo != null)
            {
                return rechazo;
            }

            var ahora = DateTime.Now;
            var numero = (await _context.tintaEntrega
                .Where(e => e.idRequerimiento == idRequerimiento)
                .MaxAsync(e => (int?)e.numero) ?? 0) + 1;

            // La entrega no mueve existencia: el lote baja al confirmar la recepción (T28)
            _context.tintaEntrega.Add(new tintaEntrega
            {
                idRequerimiento = idRequerimiento,
                idLote = dto.idLote!.Value,
                numero = numero,
                cantidad = dto.cantidad!.Value,
                idMaquina = dto.idMaquina,
                entregadoPor = usuario,
                fechaEntrega = ahora,
                recibido = false,
                registradoPor = usuario,
                fechaRegistro = ahora
            });

            TintaHelper.RegistrarTransicion(_context, requerimiento!, dto.idEstadoRequerimientoNuevo, eventos, usuario, ahora);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaRequerimientoDetalle.ObtenerAsync(_context, idRequerimiento));
        }

        // PUT api/tintaEntrega/put/77/recepcion
        [HttpPut("put/{id:int}/recepcion")]
        public async Task<ActionResult<TintaRequerimientoDetalleDto>> PutRecepcion(int id, RecepcionTintaEntregaDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }
            if (dto.idEstadoRequerimientoEsperado is not int idEstadoEsperado)
            {
                return BadRequest(new { mensaje = "idEstadoRequerimientoEsperado es requerido" });
            }

            // El requerimiento sale de la entrega
            var idRequerimiento = await _context.tintaEntrega
                .Where(e => e.idEntrega == id)
                .Select(e => (int?)e.idRequerimiento)
                .FirstOrDefaultAsync();
            if (idRequerimiento == null)
            {
                return NotFound(new { mensaje = $"No se encontró la entrega con el id {id}" });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            var movimientos = dto.movimientos ?? new List<TintaMovimientoDto>();
            var eventos = dto.eventos ?? new List<TintaRequerimientoEventoDto>();

            if (dto.cantidadRecibida is not decimal recibida || recibida < 0 || recibida >= MaxGramos)
            {
                errores.Add("cantidadRecibida es requerida y no puede ser negativa");
            }
            await TintaMovimientos.ValidarAsync(_context, movimientos, new TintaMovimientos.Referencias(), errores);

            var estadosRequerimiento = await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteRequerimiento);
            TintaHelper.ValidarEstadoNuevo(dto.idEstadoRequerimientoNuevo, estadosRequerimiento, "idEstadoRequerimientoNuevo", errores);
            await TintaHelper.ValidarEventosAsync(_context, eventos, idRequerimiento.Value, estadosRequerimiento, errores);

            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Con el requerimiento bloqueado: estado esperado, entrega pendiente y existencia del lote
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var (requerimiento, rechazo) = await TintaHelper.BloquearYValidarRequerimientoAsync(_context, idRequerimiento.Value, idEstadoEsperado);
            if (rechazo != null)
            {
                return rechazo;
            }

            var entrega = await _context.tintaEntrega.FirstAsync(e => e.idEntrega == id);
            if (entrega.recibido)
            {
                return Conflict(new { mensaje = $"La entrega {entrega.numero} ya estaba recibida" });
            }

            var sinExistencia = await TintaMovimientos.VerificarExistenciaAsync(_context, movimientos);
            if (sinExistencia != null)
            {
                return Conflict(sinExistencia);
            }

            // 3. Recepción, movimientos ligados a la entrega y transición
            var ahora = DateTime.Now;
            entrega.recibido = true;
            entrega.cantidadRecibida = dto.cantidadRecibida;
            entrega.recibidoPor = usuario;
            entrega.fechaRecepcion = ahora;
            entrega.actualizadoPor = usuario;
            entrega.fechaActualizacion = ahora;

            var destinos = new TintaMovimientos.Destinos { entrega = entrega };
            foreach (var movimiento in movimientos)
            {
                _context.tintaMovimiento.Add(TintaMovimientos.Crear(movimiento, idRequerimiento, usuario, ahora, destinos));
            }

            TintaHelper.RegistrarTransicion(_context, requerimiento!, dto.idEstadoRequerimientoNuevo, eventos, usuario, ahora);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaRequerimientoDetalle.ObtenerAsync(_context, idRequerimiento.Value));
        }
    }
}
