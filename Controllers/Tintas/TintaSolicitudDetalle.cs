using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    // Detalle de una solicitud a bodega (T35). También es la respuesta de T37 a T40, por eso vive fuera del controller
    public static class TintaSolicitudDetalle
    {
        public static async Task<TintaSolicitudDetalleDto?> ObtenerAsync(base_nuevaContext context, int idSolicitud)
        {
            var fila = await context.tintaSolicitud
                .AsNoTracking()
                .Where(s => s.idSolicitud == idSolicitud)
                .Select(s => new
                {
                    solicitud = new TintaSolicitudDetalleDto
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
                            .Select(l => new TintaSolicitudLineaDetalleDto
                            {
                                idLinea = l.idLinea,
                                idTintaBase = l.idTintaBase,
                                itemCodeSap = l.idTintaBaseNavigation.itemCodeSap,
                                descripcion = l.idTintaBaseNavigation.descripcion,
                                marca = l.idTintaBaseNavigation.marca,
                                unidadSap = l.idTintaBaseNavigation.unidadSap,
                                factorGramos = l.idTintaBaseNavigation.factorGramos,
                                cantidadSolicitada = l.cantidadSolicitada,
                                cantidadEntregada = l.tintaSolicitudEntrega.Sum(e => (decimal?)e.cantidad) ?? 0,
                                cantidadRecibida = l.tintaSolicitudEntrega.Where(e => e.recibido).Sum(e => (decimal?)e.cantidad) ?? 0,
                                enCompras = l.enCompras,
                                entregas = l.tintaSolicitudEntrega
                                    .OrderBy(e => e.fechaEntrega)
                                    .ThenBy(e => e.idEntregaBodega)
                                    .Select(e => new TintaSolicitudEntregaDto
                                    {
                                        idEntregaBodega = e.idEntregaBodega,
                                        cantidad = e.cantidad,
                                        transferenciaSap = e.transferenciaSap,
                                        entregadoPor = e.entregadoPor,
                                        nombreEntregadoPor = e.entregadoPor == null ? null : e.entregadoPorNavigation.nombres + " " + e.entregadoPorNavigation.apellidos,
                                        fechaEntrega = e.fechaEntrega,
                                        recibido = e.recibido,
                                        recibidoPor = e.recibidoPor,
                                        nombreRecibidoPor = e.recibidoPor == null ? null : e.recibidoPorNavigation.nombres + " " + e.recibidoPorNavigation.apellidos,
                                        fechaRecepcion = e.fechaRecepcion
                                    })
                                    .ToList()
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
                .FirstOrDefaultAsync();

            if (fila == null)
            {
                return null;
            }

            fila.solicitud.requerimientos = fila.requerimientos.Select(r => new TintaSolicitudRequerimientoDto
            {
                idRequerimiento = r.idRequerimiento,
                oF = r.oF,
                codigoColor = r.codigoColor,
                hexadecimal = r.hexadecimal,
                pliegos = TintaHelper.ConvertirPliegos(r.pliegosTexto)
            }).ToList();

            return fila.solicitud;
        }
    }
}
