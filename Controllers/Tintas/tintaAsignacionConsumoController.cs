using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaAsignacionConsumoController : ControllerBase
    {
        private readonly base_nuevaContext _context;

        public tintaAsignacionConsumoController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaAsignacionConsumo/get/filtros?desde=2026-12-01&hasta=2026-12-15&oF=18544&idColor=30
        [HttpGet("get/filtros")]
        public async Task<ActionResult<IEnumerable<TintaConsumoDto>>> GetConsumos(
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta,
            [FromQuery] int? oF,
            [FromQuery] int? idColor)
        {
            if (desde is not DateTime inicio || hasta is not DateTime fin)
            {
                return BadRequest(new { mensaje = "desde y hasta son requeridos" });
            }
            if (fin < inicio)
            {
                return BadRequest(new { mensaje = "hasta no puede ser anterior a desde" });
            }
            // Una fecha sin hora incluye todo ese día
            var limite = fin.TimeOfDay == TimeSpan.Zero ? fin.AddDays(1) : fin.AddTicks(1);

            // Requerimientos cerrados (no archivados) en el rango de fechaCierre
            var requerimientos = _context.tintaRequerimiento
                .AsNoTracking()
                .Where(r => !r.archivado
                    && r.idEstado == TintaEstados.RequerimientoCerrada
                    && r.fechaCierre >= inicio
                    && r.fechaCierre < limite);

            if (oF is int numeroOf)
            {
                requerimientos = requerimientos.Where(r => r.oF == numeroOf);
            }
            if (idColor is int color)
            {
                requerimientos = requerimientos.Where(r => r.idColor == color);
            }

            var filas = await requerimientos
                .OrderByDescending(r => r.fechaCierre)
                .ThenByDescending(r => r.idRequerimiento)
                .Select(r => new
                {
                    consumo = new TintaConsumoDto
                    {
                        idRequerimiento = r.idRequerimiento,
                        oF = r.oF,
                        clienteOf = r.oFNavigation.clienteOf,
                        productoOf = r.oFNavigation.productoOf,
                        color = new TintaRequerimientoColorDto
                        {
                            idColor = r.idColor,
                            codigo = r.idColorNavigation.codigo,
                            hexadecimal = r.idColorNavigation.hexadecimal
                        },
                        fechaCierre = r.fechaCierre,
                        pliegosEntregados = r.idProcesoNavigation.pliegosEntregados,
                        coberturaPorcentaje = r.coberturaPorcentaje,
                        cantidadEstimada = r.cantidadEstimada,
                        consumoGramos = r.tintaAsignacionConsumo.Sum(a => (decimal?)a.cantidad) ?? 0,
                        asignaciones = r.tintaAsignacionConsumo
                            .OrderBy(a => a.idAsignacion)
                            .Select(a => new TintaConsumoAsignacionDto
                            {
                                idLote = a.idLote,
                                codigoLote = a.idLoteNavigation.codigo,
                                cantidad = a.cantidad,
                                metodo = a.metodo
                            })
                            .ToList()
                    },
                    // procesoImpresora guarda los pliegos como texto; se convierten después
                    pliegosTexto = r.idProcesoNavigation.procesoImpresora
                        .OrderByDescending(p => p.idProcesoImpresora)
                        .Select(p => p.cantidadPliegosImprimir)
                        .FirstOrDefault()
                })
                .AsSplitQuery()
                .ToListAsync();

            var resultado = filas.Select(x =>
            {
                x.consumo.pliegos = TintaHelper.ConvertirPliegos(x.pliegosTexto);
                return x.consumo;
            }).ToList();

            return Ok(resultado);
        }
    }
}
