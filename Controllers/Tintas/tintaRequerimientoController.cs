using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaRequerimientoController : ControllerBase
    {
        private const string TipoExistenciaLote = "Lote";

        private readonly base_nuevaContext _context;

        public tintaRequerimientoController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaRequerimiento/get?finalizadosDesde=2026-12-01&oF=18540&idMaquina=7&idEstado=37&idEstado=38
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaRequerimientoTarjetaDto>>> GetTintaRequerimiento(
            [FromQuery] DateTime? finalizadosDesde,
            [FromQuery] int? oF,
            [FromQuery] int? idMaquina,
            [FromQuery] List<int>? idEstado)
        {
            var requerimientos = _context.tintaRequerimiento
                .AsNoTracking()
                .Where(r => !r.archivado);

            // Finalizados = Cerrada o Cancelada; sin finalizadosDesde solo se muestran los que siguen abiertos
            if (finalizadosDesde is DateTime desde)
            {
                requerimientos = requerimientos.Where(r =>
                    !(r.cancelado || r.idEstado == TintaEstados.RequerimientoCerrada || r.idEstado == TintaEstados.RequerimientoCancelada)
                    || (r.fechaCierre ?? r.fechaActualizacion) >= desde);
            }
            else
            {
                requerimientos = requerimientos.Where(r =>
                    !r.cancelado && r.idEstado != TintaEstados.RequerimientoCerrada && r.idEstado != TintaEstados.RequerimientoCancelada);
            }

            if (oF is int numeroOf)
            {
                requerimientos = requerimientos.Where(r => r.oF == numeroOf);
            }
            if (idMaquina is int maquina)
            {
                requerimientos = requerimientos.Where(r => r.idProcesoNavigation.idTableroNavigation.idMaquina == maquina);
            }
            if (idEstado is { Count: > 0 })
            {
                requerimientos = requerimientos.Where(r => idEstado.Contains(r.idEstado));
            }

            var existenciasLote = _context.vw_existenciaTinta.Where(e => e.tipoExistencia == TipoExistenciaLote);

            var filas = await requerimientos
                .OrderBy(r => r.idProcesoNavigation.fechaVencimiento)
                .ThenBy(r => r.idRequerimiento)
                .Select(r => new
                {
                    tarjeta = new TintaRequerimientoTarjetaDto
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
                        idEstado = r.idEstado,
                        nombreEstado = r.idEstadoNavigation.nombreEstado,
                        idEstadoPrevio = r.idEstadoPrevio,
                        nombreEstadoPrevio = r.idEstadoPrevioNavigation.nombreEstado,
                        formulador = r.formulador,
                        nombreFormulador = r.formulador == null
                            ? null
                            : r.formuladorNavigation.nombres + " " + r.formuladorNavigation.apellidos,
                        cantidadEstimada = r.cantidadEstimada,
                        coberturaPorcentaje = r.coberturaPorcentaje,
                        receta = r.idRecetaVersion == null ? null : new TintaRequerimientoRecetaDto
                        {
                            idRecetaVersion = r.idRecetaVersionNavigation.idRecetaVersion,
                            codigo = r.idRecetaVersionNavigation.idRecetaNavigation.codigo,
                            numero = r.idRecetaVersionNavigation.numero
                        },
                        ultimoIntento = r.tintaIntento
                            .OrderByDescending(i => i.numero)
                            .Select(i => new TintaRequerimientoIntentoDto
                            {
                                numero = i.numero,
                                idEstado = i.idEstado,
                                nombreEstado = i.idEstadoNavigation.nombreEstado,
                                deltaE = i.deltaE
                            })
                            .FirstOrDefault(),
                        idSobranteReservado = r.tintaSobranteidRequerimientoReservaNavigation
                            .OrderByDescending(s => s.idSobrante)
                            .Select(s => (int?)s.idSobrante)
                            .FirstOrDefault(),
                        codigoSobranteReservado = r.tintaSobranteidRequerimientoReservaNavigation
                            .OrderByDescending(s => s.idSobrante)
                            .Select(s => s.codigo)
                            .FirstOrDefault(),
                        loteActual = r.tintaLote
                            .OrderByDescending(l => l.fechaPreparacion)
                            .ThenByDescending(l => l.idLote)
                            .Select(l => new TintaRequerimientoLoteDto
                            {
                                idLote = l.idLote,
                                codigo = l.codigo,
                                existenciaGramos = existenciasLote
                                    .Where(e => e.idExistencia == l.idLote)
                                    .Select(e => e.existenciaGramos)
                                    .FirstOrDefault() ?? 0
                            })
                            .FirstOrDefault(),
                        entregasSinRecibir = r.tintaEntrega.Count(e => !e.recibido),
                        solicitudAbierta = r.idSolicitud
                            .Where(s => !s.cancelado && !s.archivado && s.idEstado != TintaEstados.SolicitudEntregada)
                            .OrderByDescending(s => s.idSolicitud)
                            .Select(s => new TintaRequerimientoSolicitudDto
                            {
                                idSolicitud = s.idSolicitud,
                                codigo = s.codigo
                            })
                            .FirstOrDefault(),
                        fechaActualizacion = r.fechaActualizacion
                    },
                    // procesoImpresora guarda los pliegos como texto
                    pliegosTexto = r.idProcesoNavigation.procesoImpresora
                        .OrderByDescending(p => p.idProcesoImpresora)
                        .Select(p => p.cantidadPliegosImprimir)
                        .FirstOrDefault()
                })
                .ToListAsync();

            var nombresMaterial = await TintaHelper.ObtenerNombresMaterialAsync(_context, filas.Select(x => x.tarjeta.idMaterialPlanificado));

            var tarjetas = filas.Select(x =>
            {
                x.tarjeta.pliegos = TintaHelper.ConvertirPliegos(x.pliegosTexto);
                if (x.tarjeta.idMaterialPlanificado != null && nombresMaterial.TryGetValue(x.tarjeta.idMaterialPlanificado, out var nombre))
                {
                    x.tarjeta.nombreMaterialPlanificado = nombre;
                }
                return x.tarjeta;
            }).ToList();

            return Ok(tarjetas);
        }
    }
}
