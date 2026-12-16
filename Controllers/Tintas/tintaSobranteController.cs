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
    }
}
