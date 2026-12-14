using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaMotivoRechazoController : ControllerBase
    {
        private readonly base_nuevaContext _context;

        public tintaMotivoRechazoController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaMotivoRechazo/get?incluirInactivos=false
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaCatalogoDto>>> GetTintaMotivoRechazo([FromQuery] bool incluirInactivos = false)
        {
            var motivos = _context.tintaMotivoRechazo.AsNoTracking();

            if (!incluirInactivos)
            {
                motivos = motivos.Where(m => m.activo);
            }

            // Por id para respetar el orden de carga ("Otro" queda al final)
            var resultado = await motivos
                .OrderBy(m => m.idMotivoRechazo)
                .Select(m => new TintaCatalogoDto
                {
                    id = m.idMotivoRechazo,
                    nombre = m.nombre,
                    activo = m.activo
                })
                .ToListAsync();

            return Ok(resultado);
        }
    }
}
