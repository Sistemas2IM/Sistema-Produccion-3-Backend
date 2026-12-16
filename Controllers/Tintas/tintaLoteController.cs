using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaLoteController : ControllerBase
    {
        private const string TipoExistenciaLote = "Lote";

        private readonly base_nuevaContext _context;

        public tintaLoteController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaLote/get/compartibles?idColor=12&idMaterial=0200300482&preparadosDesde=2026-12-15T06:00:00&excluirRequerimiento=104
        [HttpGet("get/compartibles")]
        public async Task<ActionResult<IEnumerable<TintaLoteCompartibleDto>>> GetCompartibles(
            [FromQuery] int? idColor,
            [FromQuery] string? idMaterial,
            [FromQuery] DateTime? preparadosDesde,
            [FromQuery] int? excluirRequerimiento)
        {
            if (idColor is not int color)
            {
                return BadRequest(new { mensaje = "idColor es requerido" });
            }
            if (preparadosDesde is not DateTime desde)
            {
                return BadRequest(new { mensaje = "preparadosDesde es requerido" });
            }

            var existencias = _context.vw_existenciaTinta.Where(e => e.tipoExistencia == TipoExistenciaLote);

            // Lotes del color preparados en el turno, con su existencia en laboratorio
            var lotes = _context.tintaLote
                .AsNoTracking()
                .Where(l => l.idRecetaVersionNavigation.idRecetaNavigation.idColor == color && l.fechaPreparacion >= desde);

            if (TintaHelper.Limpiar(idMaterial) is string material)
            {
                lotes = lotes.Where(l => l.idRecetaVersionNavigation.idMaterial == material);
            }
            if (excluirRequerimiento is int excluir)
            {
                lotes = lotes.Where(l => l.idRequerimientoOrigen != excluir);
            }

            var resultado = await lotes
                .Select(l => new
                {
                    lote = l,
                    existencia = existencias.Where(e => e.idExistencia == l.idLote).Select(e => e.existenciaGramos).FirstOrDefault() ?? 0
                })
                .Where(x => x.existencia > 0)
                .OrderByDescending(x => x.lote.fechaPreparacion)
                .ThenByDescending(x => x.lote.idLote)
                .Select(x => new TintaLoteCompartibleDto
                {
                    idLote = x.lote.idLote,
                    codigo = x.lote.codigo,
                    idRequerimientoOrigen = x.lote.idRequerimientoOrigen,
                    oFOrigen = x.lote.idRequerimientoOrigenNavigation.oF,
                    idRecetaVersion = x.lote.idRecetaVersion,
                    codigoReceta = x.lote.idRecetaVersionNavigation.idRecetaNavigation.codigo,
                    numeroVersion = x.lote.idRecetaVersionNavigation.numero,
                    idMaterial = x.lote.idRecetaVersionNavigation.idMaterial,
                    nombreMaterial = x.lote.idRecetaVersionNavigation.idMaterialNavigation.nombreMaterial,
                    fechaPreparacion = x.lote.fechaPreparacion,
                    cantidadPreparada = x.lote.cantidadPreparada,
                    existenciaGramos = x.existencia,
                    ubicacion = x.lote.ubicacion
                })
                .ToListAsync();

            return Ok(resultado);
        }
    }
}
