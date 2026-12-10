using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaColorController : ControllerBase
    {
        private readonly base_nuevaContext _context;

        public tintaColorController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaColor/get?buscar=186&soloActivos=true
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaColorDto>>> GetTintaColor([FromQuery] string? buscar, [FromQuery] bool soloActivos = true)
        {
            var colores = _context.tintaColor.AsNoTracking();

            if (soloActivos)
            {
                colores = colores.Where(c => c.activo);
            }

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var texto = buscar.Trim();
                colores = colores.Where(c => c.codigo.Contains(texto) || c.nombre.Contains(texto));
            }

            var resultado = await colores
                .OrderBy(c => c.codigo)
                .Select(c => new TintaColorDto
                {
                    idColor = c.idColor,
                    codigo = c.codigo,
                    nombre = c.nombre,
                    esPantone = c.esPantone,
                    hexadecimal = c.hexadecimal,
                    cmykC = c.cmykC,
                    cmykM = c.cmykM,
                    cmykY = c.cmykY,
                    cmykK = c.cmykK,
                    rgbR = c.rgbR,
                    rgbG = c.rgbG,
                    rgbB = c.rgbB,
                    activo = c.activo
                })
                .ToListAsync();

            return Ok(resultado);
        }
    }
}
