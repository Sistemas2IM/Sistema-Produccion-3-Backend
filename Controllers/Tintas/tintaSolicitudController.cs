using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaSolicitudController : ControllerBase
    {
        private readonly base_nuevaContext _context;

        public tintaSolicitudController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaSolicitud/get?idEstado=52&idEstado=54&desde=2026-12-01&idRequerimiento=107
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaSolicitudListaDto>>> GetTintaSolicitud(
            [FromQuery] List<int>? idEstado,
            [FromQuery] DateTime? desde,
            [FromQuery] int? idRequerimiento)
        {
            var solicitudes = _context.tintaSolicitud
                .AsNoTracking()
                .Where(s => !s.archivado);

            if (idEstado is { Count: > 0 })
            {
                solicitudes = solicitudes.Where(s => idEstado.Contains(s.idEstado));
            }
            if (desde is DateTime fecha)
            {
                solicitudes = solicitudes.Where(s => s.fechaSolicitud >= fecha);
            }
            if (idRequerimiento is int requerimiento)
            {
                solicitudes = solicitudes.Where(s => s.idRequerimiento.Any(r => r.idRequerimiento == requerimiento));
            }

            var filas = await solicitudes
                .OrderByDescending(s => s.fechaSolicitud)
                .ThenByDescending(s => s.idSolicitud)
                .Select(s => new
                {
                    solicitud = new TintaSolicitudListaDto
                    {
                        idSolicitud = s.idSolicitud,
                        codigo = s.codigo,
                        fechaSolicitud = s.fechaSolicitud,
                        solicitadoPor = s.solicitadoPor,
                        nombreSolicitadoPor = s.solicitadoPor == null ? null : s.solicitadoPorNavigation.nombres + " " + s.solicitadoPorNavigation.apellidos,
                        motivo = s.motivo,
                        idEstado = s.idEstado,
                        nombreEstado = s.idEstadoNavigation.nombreEstado,
                        cancelado = s.cancelado,
                        lineas = s.tintaSolicitudLinea
                            .OrderBy(l => l.idLinea)
                            .Select(l => new TintaSolicitudLineaDto
                            {
                                idLinea = l.idLinea,
                                idTintaBase = l.idTintaBase,
                                descripcion = l.idTintaBaseNavigation.descripcion,
                                unidadSap = l.idTintaBaseNavigation.unidadSap,
                                cantidadSolicitada = l.cantidadSolicitada,
                                cantidadEntregada = l.tintaSolicitudEntrega.Sum(e => (decimal?)e.cantidad) ?? 0,
                                cantidadRecibida = l.tintaSolicitudEntrega.Where(e => e.recibido).Sum(e => (decimal?)e.cantidad) ?? 0,
                                enCompras = l.enCompras
                            })
                            .ToList()
                    },
                    // procesoImpresora guarda los pliegos como texto; se convierten después
                    requerimientos = s.idRequerimiento
                        .OrderBy(r => r.idRequerimiento)
                        .Select(r => new
                        {
                            r.idRequerimiento,
                            r.oF,
                            codigoColor = r.idColorNavigation.codigo,
                            r.idColorNavigation.hexadecimal,
                            pliegosTexto = r.idProcesoNavigation.procesoImpresora
                                .OrderByDescending(p => p.idProcesoImpresora)
                                .Select(p => p.cantidadPliegosImprimir)
                                .FirstOrDefault()
                        })
                        .ToList()
                })
                .AsSplitQuery()
                .ToListAsync();

            var resultado = filas.Select(x =>
            {
                x.solicitud.requerimientos = x.requerimientos.Select(r => new TintaSolicitudRequerimientoDto
                {
                    idRequerimiento = r.idRequerimiento,
                    oF = r.oF,
                    codigoColor = r.codigoColor,
                    hexadecimal = r.hexadecimal,
                    pliegos = TintaHelper.ConvertirPliegos(r.pliegosTexto)
                }).ToList();
                return x.solicitud;
            }).ToList();

            return Ok(resultado);
        }

        // GET api/tintaSolicitud/get/88
        [HttpGet("get/{id:int}")]
        public async Task<ActionResult<TintaSolicitudDetalleDto>> GetTintaSolicitudDetalle(int id)
        {
            var solicitud = await TintaSolicitudDetalle.ObtenerAsync(_context, id);
            if (solicitud == null)
            {
                return NotFound(new { mensaje = $"No se encontró la solicitud con el id {id}" });
            }

            return Ok(solicitud);
        }
    }
}
