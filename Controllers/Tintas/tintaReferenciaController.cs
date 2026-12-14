using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaReferenciaController : ControllerBase
    {
        private readonly base_nuevaContext _context;

        public tintaReferenciaController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaReferencia/get?incluirInactivos=false
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaCatalogoDto>>> GetTintaReferencia([FromQuery] bool incluirInactivos = false)
        {
            var referencias = _context.tintaReferencia.AsNoTracking();

            if (!incluirInactivos)
            {
                referencias = referencias.Where(r => r.activo);
            }

            // Por id para respetar el orden de carga ("Otra" queda al final)
            var resultado = await referencias
                .OrderBy(r => r.idReferencia)
                .Select(r => new TintaCatalogoDto
                {
                    id = r.idReferencia,
                    nombre = r.nombre,
                    activo = r.activo
                })
                .ToListAsync();

            return Ok(resultado);
        }
    }
}
