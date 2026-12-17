using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaSolicitudEntregaController : ControllerBase
    {
        private const string MensajeDatosInvalidos = "Hay datos inválidos en la solicitud";
        private const int MaxTransferenciaSap = 30;
        private const decimal MaxCantidad = 1_000_000_000;

        private readonly base_nuevaContext _context;

        public tintaSolicitudEntregaController(base_nuevaContext context)
        {
            _context = context;
        }

        // POST api/tintaSolicitudEntrega/post
        [HttpPost("post")]
        public async Task<ActionResult<TintaSolicitudDetalleDto>> PostTintaSolicitudEntrega(AddTintaSolicitudEntregaDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }
            if (dto.idLinea is not int idLinea)
            {
                return BadRequest(new { mensaje = "idLinea es requerido" });
            }

            // La solicitud sale de la línea
            var idSolicitud = await _context.tintaSolicitudLinea
                .Where(l => l.idLinea == idLinea)
                .Select(l => (int?)l.idSolicitud)
                .FirstOrDefaultAsync();
            if (idSolicitud == null)
            {
                return NotFound(new { mensaje = $"No se encontró la línea con el id {idLinea}" });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            if (dto.cantidad is not decimal cantidad || cantidad <= 0 || cantidad >= MaxCantidad)
            {
                errores.Add("cantidad debe ser mayor a 0");
            }
            var transferenciaSap = TintaHelper.Limpiar(dto.transferenciaSap);
            if (transferenciaSap == null)
            {
                errores.Add("transferenciaSap es requerida");
            }
            else if (transferenciaSap.Length > MaxTransferenciaSap)
            {
                errores.Add($"transferenciaSap no puede exceder {MaxTransferenciaSap} caracteres");
            }
            if (dto.solicitud?.idEstadoEsperado == null)
            {
                errores.Add("solicitud.idEstadoEsperado es requerido");
            }
            if (dto.solicitud?.idEstadoNuevo is int idEstadoNuevo
                && !(await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteSolicitud)).Contains(idEstadoNuevo))
            {
                errores.Add($"solicitud.idEstadoNuevo {idEstadoNuevo} no es un estado de solicitud a bodega");
            }
            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Con la solicitud bloqueada: no archivada ni cancelada y en el estado esperado
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var solicitud = await TintaHelper.BloquearSolicitudAsync(_context, idSolicitud.Value);
            if (solicitud!.archivado || solicitud.cancelado)
            {
                return Conflict(new { mensaje = $"La solicitud {solicitud.codigo} está {(solicitud.archivado ? "archivada" : "cancelada")}" });
            }
            if (solicitud.idEstado != dto.solicitud!.idEstadoEsperado)
            {
                return Conflict(new
                {
                    mensaje = "La solicitud cambió de estado; actualice e intente de nuevo",
                    idEstadoActual = solicitud.idEstado
                });
            }

            // 3. Entrega (no mueve existencia: la tinta aún no llega al laboratorio), línea y estado de la solicitud
            var ahora = DateTime.Now;
            _context.tintaSolicitudEntrega.Add(new tintaSolicitudEntrega
            {
                idLinea = idLinea,
                cantidad = dto.cantidad!.Value,
                transferenciaSap = transferenciaSap!,
                entregadoPor = usuario,
                fechaEntrega = ahora,
                recibido = false,
                registradoPor = usuario,
                fechaRegistro = ahora
            });

            if (dto.quitarEnCompras == true)
            {
                var linea = await _context.tintaSolicitudLinea.FirstAsync(l => l.idLinea == idLinea);
                linea.enCompras = false;
                linea.actualizadoPor = usuario;
                linea.fechaActualizacion = ahora;
            }

            if (dto.solicitud.idEstadoNuevo is int estadoNuevo)
            {
                solicitud.idEstado = estadoNuevo;
            }
            solicitud.actualizadoPor = usuario;
            solicitud.fechaActualizacion = ahora;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaSolicitudDetalle.ObtenerAsync(_context, idSolicitud.Value));
        }

        // PUT api/tintaSolicitudEntrega/put/61/recepcion
        [HttpPut("put/{id:int}/recepcion")]
        public async Task<ActionResult<TintaSolicitudDetalleDto>> PutRecepcion(int id, RecepcionTintaSolicitudEntregaDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }

            // La solicitud sale de la entrega
            var idSolicitud = await _context.tintaSolicitudEntrega
                .Where(e => e.idEntregaBodega == id)
                .Select(e => (int?)e.idLineaNavigation.idSolicitud)
                .FirstOrDefaultAsync();
            if (idSolicitud == null)
            {
                return NotFound(new { mensaje = $"No se encontró la entrega de bodega con el id {id}" });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            var movimientos = dto.movimientos ?? new List<TintaMovimientoDto>();
            var transiciones = dto.requerimientos ?? new List<TintaSolicitudTransicionDto>();

            if (movimientos.Count == 0)
            {
                errores.Add("movimientos debe tener al menos un elemento");
            }
            await TintaMovimientos.ValidarAsync(_context, movimientos, new TintaMovimientos.Referencias(), errores);

            if (dto.solicitud?.idEstadoEsperado == null)
            {
                errores.Add("solicitud.idEstadoEsperado es requerido");
            }
            if (dto.solicitud?.idEstadoNuevo is int idEstadoNuevo
                && !(await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteSolicitud)).Contains(idEstadoNuevo))
            {
                errores.Add($"solicitud.idEstadoNuevo {idEstadoNuevo} no es un estado de solicitud a bodega");
            }

            // Los requerimientos que se liberan deben estar ligados a la solicitud
            await TintaSolicitudTransiciones.ValidarAsync(_context, transiciones, errores);
            var idsEnviados = transiciones.Select(t => t?.idRequerimiento).OfType<int>().Distinct().ToList();
            var ligados = (await _context.tintaSolicitud
                .Where(s => s.idSolicitud == idSolicitud)
                .SelectMany(s => s.idRequerimiento.Select(r => r.idRequerimiento))
                .ToListAsync()).ToHashSet();
            errores.AddRange(idsEnviados.Where(r => !ligados.Contains(r)).Select(r => $"requerimientos: el requerimiento {r} no está ligado a esta solicitud"));

            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Bloqueos: requerimientos (en orden de id) y después la solicitud, el mismo orden que el alta
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var (requerimientos, rechazo) = await TintaSolicitudTransiciones.BloquearAsync(_context, transiciones);
            if (rechazo != null)
            {
                return rechazo;
            }

            var solicitud = await TintaHelper.BloquearSolicitudAsync(_context, idSolicitud.Value);
            if (solicitud!.archivado || solicitud.cancelado)
            {
                return Conflict(new { mensaje = $"La solicitud {solicitud.codigo} está {(solicitud.archivado ? "archivada" : "cancelada")}" });
            }
            if (solicitud.idEstado != dto.solicitud!.idEstadoEsperado)
            {
                return Conflict(new
                {
                    mensaje = "La solicitud cambió de estado; actualice e intente de nuevo",
                    idEstadoActual = solicitud.idEstado
                });
            }

            var entrega = await _context.tintaSolicitudEntrega.FirstAsync(e => e.idEntregaBodega == id);
            if (entrega.recibido)
            {
                return Conflict(new { mensaje = $"La entrega {entrega.transferenciaSap} ya estaba recibida" });
            }

            var sinExistencia = await TintaMovimientos.VerificarExistenciaAsync(_context, movimientos);
            if (sinExistencia != null)
            {
                return Conflict(sinExistencia);
            }

            // 3. Recepción, entrada de existencia ligada a la entrega, estado de la solicitud y requerimientos liberados
            var ahora = DateTime.Now;
            entrega.recibido = true;
            entrega.recibidoPor = usuario;
            entrega.fechaRecepcion = ahora;

            var destinos = new TintaMovimientos.Destinos { entregaBodega = entrega };
            foreach (var movimiento in movimientos)
            {
                _context.tintaMovimiento.Add(TintaMovimientos.Crear(movimiento, null, usuario, ahora, destinos));
            }

            if (dto.solicitud.idEstadoNuevo is int estadoNuevo)
            {
                solicitud.idEstado = estadoNuevo;
            }
            solicitud.actualizadoPor = usuario;
            solicitud.fechaActualizacion = ahora;

            TintaSolicitudTransiciones.Aplicar(_context, transiciones, requerimientos!, usuario, ahora);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaSolicitudDetalle.ObtenerAsync(_context, idSolicitud.Value));
        }
    }
}
