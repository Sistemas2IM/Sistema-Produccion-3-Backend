using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaBaseController : ControllerBase
    {
        private readonly base_nuevaContext _context;

        public tintaBaseController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaBase/get?soloActivas=true
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaBaseDto>>> GetTintaBase([FromQuery] bool soloActivas = true)
        {
            var tintas = _context.tintaBase.AsNoTracking();

            if (soloActivas)
            {
                tintas = tintas.Where(t => t.activo);
            }

            var existencias = _context.vw_existenciaTinta.Where(e => e.tipoExistencia == "Base");

            // Una tinta sin movimientos no aparece en la vista: existencia 0
            var resultado = await (
                from t in tintas
                join e in existencias on (int?)t.idTintaBase equals e.idExistencia into ex
                from e in ex.DefaultIfEmpty()
                orderby t.descripcion
                select new TintaBaseDto
                {
                    idTintaBase = t.idTintaBase,
                    itemCodeSap = t.itemCodeSap,
                    descripcion = t.descripcion,
                    marca = t.marca,
                    unidadSap = t.unidadSap,
                    factorGramos = t.factorGramos,
                    activo = t.activo,
                    existenciaGramos = e.existenciaGramos ?? 0,
                    ultimoMovimiento = e.ultimoMovimiento
                })
                .ToListAsync();

            return Ok(resultado);
        }
    }
}
