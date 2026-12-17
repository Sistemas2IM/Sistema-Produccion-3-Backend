using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaSolicitudLineaController : ControllerBase
    {
        private const string MensajeDatosInvalidos = "Hay datos inválidos en la solicitud";

        private readonly base_nuevaContext _context;

        public tintaSolicitudLineaController(base_nuevaContext context)
        {
            _context = context;
        }

        // PUT api/tintaSolicitudLinea/put/200/enCompras
        [HttpPut("put/{id:int}/enCompras")]
        public async Task<ActionResult<TintaSolicitudDetalleDto>> PutEnCompras(int id, EnComprasTintaSolicitudLineaDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }

            // La solicitud sale de la línea
            var idSolicitud = await _context.tintaSolicitudLinea
                .Where(l => l.idLinea == id)
                .Select(l => (int?)l.idSolicitud)
                .FirstOrDefaultAsync();
            if (idSolicitud == null)
            {
                return NotFound(new { mensaje = $"No se encontró la línea con el id {id}" });
            }

            var errores = new List<string>();
            if (dto.enCompras == null)
            {
                errores.Add("enCompras es requerido");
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

            // Con la solicitud bloqueada: no archivada ni cancelada y en el estado esperado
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

            var ahora = DateTime.Now;
            var linea = await _context.tintaSolicitudLinea.FirstAsync(l => l.idLinea == id);
            linea.enCompras = dto.enCompras!.Value;
            linea.actualizadoPor = usuario;
            linea.fechaActualizacion = ahora;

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
    }
}
