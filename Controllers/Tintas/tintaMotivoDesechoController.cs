using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaMotivoDesechoController : ControllerBase
    {
        private readonly base_nuevaContext _context;

        public tintaMotivoDesechoController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaMotivoDesecho/get?incluirInactivos=false
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaCatalogoDto>>> GetTintaMotivoDesecho([FromQuery] bool incluirInactivos = false)
        {
            var motivos = _context.tintaMotivoDesecho.AsNoTracking();

            if (!incluirInactivos)
            {
                motivos = motivos.Where(m => m.activo);
            }

            // Por id para respetar el orden de carga
            var resultado = await motivos
                .OrderBy(m => m.idMotivoDesecho)
                .Select(m => new TintaCatalogoDto
                {
                    id = m.idMotivoDesecho,
                    nombre = m.nombre,
                    activo = m.activo
                })
                .ToListAsync();

            return Ok(resultado);
        }
    }
}
