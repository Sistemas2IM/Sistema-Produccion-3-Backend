using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    // Detalle completo de un requerimiento (T13). También es la respuesta de las acciones sobre el requerimiento
    // (T16, T21-T23, T25-T29 y T31), por eso vive fuera de los controllers. La bitácora se pide aparte (T17)
    public static class TintaRequerimientoDetalle
    {
        private const string TipoExistenciaLote = "Lote";
        private const string TipoExistenciaSobrante = "Sobrante";
        public static async Task<TintaRequerimientoDetalleDto?> ObtenerAsync(base_nuevaContext context, int id)
        {
            var encabezado = await context.tintaRequerimiento
                .AsNoTracking()
                .Where(r => r.idRequerimiento == id)
                .Select(r => new
                {
                    detalle = new TintaRequerimientoDetalleDto
                    {
                        idRequerimiento = r.idRequerimiento,
                        oF = r.oF,
                        idProceso = r.idProceso,
                        nombreProceso = r.idProcesoNavigation.nombreTarjeta,
                        clienteOf = r.oFNavigation.clienteOf,
                        productoOf = r.oFNavigation.productoOf,
                        tipoDeOrden = r.oFNavigation.tipoDeOrden,
                        reproceso = r.oFNavigation.reproceso ?? false,
                        prioridad = null,
                        color = new TintaRequerimientoColorDto
                        {
                            idColor = r.idColor,
                            codigo = r.idColorNavigation.codigo,
                            hexadecimal = r.idColorNavigation.hexadecimal
                        },
                        idMaquina = r.idProcesoNavigation.idTableroNavigation.idMaquina,
                        nombreMaquina = r.idProcesoNavigation.idTableroNavigation.idMaquinaNavigation.nombreMaquina,
                        idMaterialPlanificado = r.idProcesoNavigation.idMaterial,
                        fechaProgramada = r.idProcesoNavigation.fechaVencimiento,
                        tintasProceso = r.idProcesoNavigation.procesoImpresora
                            .OrderByDescending(p => p.idProcesoImpresora)
                            .Select(p => p.tintas)
                            .FirstOrDefault(),
                        idReferencia = r.idReferencia,
                        nombreReferencia = r.idReferenciaNavigation.nombre,
                        coberturaPorcentaje = r.coberturaPorcentaje,
                        cantidadEstimada = r.cantidadEstimada,
                        idEstado = r.idEstado,
                        nombreEstado = r.idEstadoNavigation.nombreEstado,
                        idEstadoPrevio = r.idEstadoPrevio,
                        nombreEstadoPrevio = r.idEstadoPrevioNavigation.nombreEstado,
                        fechaCierre = r.fechaCierre,
                        cancelado = r.cancelado,
                        archivado = r.archivado,
                        formulador = r.formulador,
                        nombreFormulador = r.formulador == null ? null : r.formuladorNavigation.nombres + " " + r.formuladorNavigation.apellidos,
                        registradoPor = r.registradoPor,
                        nombreRegistradoPor = r.registradoPorNavigation.nombres + " " + r.registradoPorNavigation.apellidos,
                        fechaRegistro = r.fechaRegistro,
                        actualizadoPor = r.actualizadoPor,
                        nombreActualizadoPor = r.actualizadoPor == null ? null : r.actualizadoPorNavigation.nombres + " " + r.actualizadoPorNavigation.apellidos,
                        fechaActualizacion = r.fechaActualizacion
                    },
                    pliegosTexto = r.idProcesoNavigation.procesoImpresora
                        .OrderByDescending(p => p.idProcesoImpresora)
                        .Select(p => p.cantidadPliegosImprimir)
                        .FirstOrDefault(),
                    r.idRecetaVersion
                })
                .FirstOrDefaultAsync();

            if (encabezado == null)
            {
                return null;
            }

            var detalle = encabezado.detalle;
            detalle.pliegos = TintaHelper.ConvertirPliegos(encabezado.pliegosTexto);

            if (encabezado.idRecetaVersion is int idRecetaVersion)
            {
                detalle.recetaVersion = await context.tintaRecetaVersion
                    .AsNoTracking()
                    .Where(v => v.idRecetaVersion == idRecetaVersion)
                    .Select(v => new TintaDetalleRecetaVersionDto
                    {
                        idRecetaVersion = v.idRecetaVersion,
                        idReceta = v.idReceta,
                        codigoReceta = v.idRecetaNavigation.codigo,
                        numero = v.numero,
                        idMaterial = v.idMaterial,
                        componentes = v.tintaRecetaComponente
                            .OrderBy(c => c.idRecetaComponente)
                            .Select(c => new TintaDetalleRecetaComponenteDto
                            {
                                idTintaBase = c.idTintaBase,
                                itemCodeSap = c.idTintaBaseNavigation.itemCodeSap,
                                descripcion = c.idTintaBaseNavigation.descripcion,
                                gramosBase = c.gramosBase
                            })
                            .ToList()
                    })
                    .AsSplitQuery()
                    .FirstOrDefaultAsync();
            }

            detalle.intentos = await context.tintaIntento
                .AsNoTracking()
                .Where(i => i.idRequerimiento == id)
                .OrderBy(i => i.numero)
                .Select(i => new TintaDetalleIntentoDto
                {
                    idIntento = i.idIntento,
                    numero = i.numero,
                    tipoIntento = i.tipoIntento,
                    idRecetaVersionBase = i.idRecetaVersionBase,
                    codigoRecetaBase = i.idRecetaVersionBaseNavigation.idRecetaNavigation.codigo,
                    numeroVersionBase = i.idRecetaVersionBase == null ? null : i.idRecetaVersionBaseNavigation.numero,
                    idMaterial = i.idMaterial,
                    idReferencia = i.idReferencia,
                    nombreReferencia = i.idReferenciaNavigation.nombre,
                    formulador = i.formulador,
                    nombreFormulador = i.formulador == null ? null : i.formuladorNavigation.nombres + " " + i.formuladorNavigation.apellidos,
                    cieL = i.cieL,
                    cieA = i.cieA,
                    cieB = i.cieB,
                    deltaE = i.deltaE,
                    densidad = i.densidad,
                    blancura = i.blancura,
                    justificacion = i.justificacion,
                    observaciones = i.observaciones,
                    evaluadoPor = i.evaluadoPor,
                    nombreEvaluadoPor = i.evaluadoPor == null ? null : i.evaluadoPorNavigation.nombres + " " + i.evaluadoPorNavigation.apellidos,
                    fechaEvaluacion = i.fechaEvaluacion,
                    resultadoVisual = i.resultadoVisual,
                    idMotivoRechazo = i.idMotivoRechazo,
                    nombreMotivoRechazo = i.idMotivoRechazoNavigation.nombre,
                    comentarioEvaluacion = i.comentarioEvaluacion,
                    idEstado = i.idEstado,
                    nombreEstado = i.idEstadoNavigation.nombreEstado,
                    fechaRegistro = i.fechaRegistro,
                    componentes = i.tintaIntentoComponente
                        .OrderBy(c => c.idIntentoComponente)
                        .Select(c => new TintaDetalleIntentoComponenteDto
                        {
                            idIntentoComponente = c.idIntentoComponente,
                            idTintaBase = c.idTintaBase,
                            itemCodeSap = c.idTintaBaseNavigation.itemCodeSap,
                            descripcion = c.idTintaBaseNavigation.descripcion,
                            marca = c.idTintaBaseNavigation.marca,
                            gramosBase = c.gramosBase
                        })
                        .ToList()
                })
                .AsSplitQuery()
                .ToListAsync();

            // Lotes propios más los compartidos que recibió por entregas o por "Usar lote existente" (bitácora)
            var idsLote = context.tintaLote.Where(l => l.idRequerimientoOrigen == id).Select(l => l.idLote)
                .Union(context.tintaEntrega.Where(e => e.idRequerimiento == id).Select(e => e.idLote))
                .Union(context.bitacoraRequerimientoTinta.Where(b => b.idRequerimiento == id && b.idLote != null).Select(b => b.idLote!.Value));

            var existenciasLote = context.vw_existenciaTinta.Where(e => e.tipoExistencia == TipoExistenciaLote);

            detalle.lotes = await context.tintaLote
                .AsNoTracking()
                .Where(l => idsLote.Contains(l.idLote))
                .OrderBy(l => l.fechaPreparacion)
                .ThenBy(l => l.idLote)
                .Select(l => new TintaDetalleLoteDto
                {
                    idLote = l.idLote,
                    codigo = l.codigo,
                    esPropio = l.idRequerimientoOrigen == id,
                    idRequerimientoOrigen = l.idRequerimientoOrigen,
                    oFOrigen = l.idRequerimientoOrigenNavigation.oF,
                    idRecetaVersion = l.idRecetaVersion,
                    codigoReceta = l.idRecetaVersionNavigation.idRecetaNavigation.codigo,
                    numeroVersion = l.idRecetaVersionNavigation.numero,
                    cantidadSugerida = l.cantidadSugerida,
                    cantidadPreparada = l.cantidadPreparada,
                    ubicacion = l.ubicacion,
                    formulador = l.formulador,
                    nombreFormulador = l.formulador == null ? null : l.formuladorNavigation.nombres + " " + l.formuladorNavigation.apellidos,
                    fechaPreparacion = l.fechaPreparacion,
                    existenciaGramos = existenciasLote
                        .Where(e => e.idExistencia == l.idLote)
                        .Select(e => e.existenciaGramos)
                        .FirstOrDefault() ?? 0,
                    componentes = l.tintaLoteComponente
                        .OrderBy(c => c.idLoteComponente)
                        .Select(c => new TintaDetalleLoteComponenteDto
                        {
                            idLoteComponente = c.idLoteComponente,
                            idTintaBase = c.idTintaBase,
                            idSobrante = c.idSobrante,
                            codigoSobrante = c.idSobranteNavigation.codigo,
                            // Un componente es una tinta base o un sobrante reutilizado
                            descripcion = c.idTintaBase != null
                                ? c.idTintaBaseNavigation.descripcion
                                : "Sobrante " + c.idSobranteNavigation.codigo,
                            gramosCalculados = c.gramosCalculados,
                            gramosReales = c.gramosReales,
                            esAjuste = c.esAjuste,
                            idIntentoAjuste = c.idIntentoAjuste,
                            numeroIntentoAjuste = c.idIntentoAjuste == null ? null : c.idIntentoAjusteNavigation.numero
                        })
                        .ToList(),
                    balance = context.vw_balanceLoteTinta
                        .Where(b => b.idLote == l.idLote)
                        .Select(b => new TintaDetalleBalanceDto
                        {
                            preparadoGramos = b.preparadoGramos ?? 0,
                            entregadoGramos = b.entregadoGramos,
                            recibidoGramos = b.recibidoGramos,
                            devueltoGramos = b.devueltoGramos,
                            desechoProduccionGramos = b.desechoProduccionGramos,
                            desechoLaboratorioGramos = b.desechoLaboratorioGramos,
                            remanenteLaboratorioGramos = b.remanenteLaboratorioGramos,
                            consumoProduccionGramos = b.consumoProduccionGramos ?? 0
                        })
                        .FirstOrDefault()
                })
                .AsSplitQuery()
                .ToListAsync();

            detalle.entregas = await context.tintaEntrega
                .AsNoTracking()
                .Where(e => e.idRequerimiento == id)
                .OrderBy(e => e.numero)
                .Select(e => new TintaDetalleEntregaDto
                {
                    idEntrega = e.idEntrega,
                    numero = e.numero,
                    idLote = e.idLote,
                    codigoLote = e.idLoteNavigation.codigo,
                    cantidad = e.cantidad,
                    idMaquina = e.idMaquina,
                    nombreMaquina = e.idMaquinaNavigation.nombreMaquina,
                    entregadoPor = e.entregadoPor,
                    nombreEntregadoPor = e.entregadoPor == null ? null : e.entregadoPorNavigation.nombres + " " + e.entregadoPorNavigation.apellidos,
                    fechaEntrega = e.fechaEntrega,
                    recibido = e.recibido,
                    cantidadRecibida = e.cantidadRecibida,
                    recibidoPor = e.recibidoPor,
                    nombreRecibidoPor = e.recibidoPor == null ? null : e.recibidoPorNavigation.nombres + " " + e.recibidoPorNavigation.apellidos,
                    fechaRecepcion = e.fechaRecepcion
                })
                .ToListAsync();

            detalle.devoluciones = await context.tintaDevolucion
                .AsNoTracking()
                .Where(d => d.idRequerimiento == id)
                .OrderBy(d => d.fechaDevolucion)
                .ThenBy(d => d.idDevolucion)
                .Select(d => new TintaDetalleDevolucionDto
                {
                    idDevolucion = d.idDevolucion,
                    idLote = d.idLote,
                    codigoLote = d.idLoteNavigation.codigo,
                    cantidad = d.cantidad,
                    utilizable = d.utilizable,
                    idSobrante = d.idSobrante,
                    codigoSobrante = d.idSobranteNavigation.codigo,
                    idMotivoDesecho = d.idMotivoDesecho,
                    nombreMotivoDesecho = d.idMotivoDesechoNavigation.nombre,
                    fechaDevolucion = d.fechaDevolucion,
                    registradoPor = d.registradoPor,
                    nombreRegistradoPor = d.registradoPor == null ? null : d.registradoPorNavigation.nombres + " " + d.registradoPorNavigation.apellidos
                })
                .ToListAsync();

            var existenciasSobrante = context.vw_existenciaTinta.Where(e => e.tipoExistencia == TipoExistenciaSobrante);

            detalle.sobranteReservado = await context.tintaSobrante
                .AsNoTracking()
                .Where(s => s.idRequerimientoReserva == id)
                .OrderByDescending(s => s.idSobrante)
                .Select(s => new TintaDetalleSobranteDto
                {
                    idSobrante = s.idSobrante,
                    codigo = s.codigo,
                    existenciaGramos = existenciasSobrante
                        .Where(e => e.idExistencia == s.idSobrante)
                        .Select(e => e.existenciaGramos)
                        .FirstOrDefault() ?? 0,
                    ubicacion = s.ubicacion
                })
                .FirstOrDefaultAsync();

            detalle.solicitudes = await context.tintaRequerimiento
                .AsNoTracking()
                .Where(r => r.idRequerimiento == id)
                .SelectMany(r => r.idSolicitud)
                .Where(s => !s.archivado)
                .OrderBy(s => s.idSolicitud)
                .Select(s => new TintaDetalleSolicitudDto
                {
                    idSolicitud = s.idSolicitud,
                    codigo = s.codigo,
                    idEstado = s.idEstado,
                    nombreEstado = s.idEstadoNavigation.nombreEstado
                })
                .ToListAsync();

            detalle.asignaciones = await context.tintaAsignacionConsumo
                .AsNoTracking()
                .Where(a => a.idRequerimiento == id)
                .OrderBy(a => a.fechaRegistro)
                .ThenBy(a => a.idAsignacion)
                .Select(a => new TintaDetalleAsignacionDto
                {
                    idAsignacion = a.idAsignacion,
                    idLote = a.idLote,
                    codigoLote = a.idLoteNavigation.codigo,
                    cantidad = a.cantidad,
                    metodo = a.metodo,
                    registradoPor = a.registradoPor,
                    nombreRegistradoPor = a.registradoPor == null ? null : a.registradoPorNavigation.nombres + " " + a.registradoPorNavigation.apellidos,
                    fechaRegistro = a.fechaRegistro
                })
                .ToListAsync();

            var nombresMaterial = await TintaHelper.ObtenerNombresMaterialAsync(context,
                new[] { detalle.idMaterialPlanificado, detalle.recetaVersion?.idMaterial }
                    .Concat(detalle.intentos.Select(i => i.idMaterial)));

            detalle.nombreMaterialPlanificado = NombreMaterial(nombresMaterial, detalle.idMaterialPlanificado);
            if (detalle.recetaVersion != null)
            {
                detalle.recetaVersion.nombreMaterial = NombreMaterial(nombresMaterial, detalle.recetaVersion.idMaterial);
            }
            foreach (var intento in detalle.intentos)
            {
                intento.nombreMaterial = NombreMaterial(nombresMaterial, intento.idMaterial);
            }

            return detalle;
        }

        private static string? NombreMaterial(Dictionary<string, string> nombres, string? idMaterial) =>
            idMaterial != null && nombres.TryGetValue(idMaterial, out var nombre) ? nombre : null;
    }
}
