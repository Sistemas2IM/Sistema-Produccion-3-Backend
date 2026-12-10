using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaColorController : ControllerBase
    {
        private const int MaxCodigo = 30;
        private const int MaxNombre = 100;

        private static readonly Regex HexadecimalValido = new("^#[0-9A-Fa-f]{6}$");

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

        // POST api/tintaColor/post
        [HttpPost("post")]
        public async Task<IActionResult> PostTintaColor(AddTintaColorDto dto)
        {
            var error = ValidarColor(dto);
            if (error != null)
            {
                return BadRequest(new { mensaje = error });
            }

            var usuario = await ObtenerUsuarioActivoAsync(dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = "usuario no existe o está inactivo" });
            }

            var codigo = dto.codigo!.Trim();
            if (await _context.tintaColor.AnyAsync(c => c.codigo == codigo))
            {
                return Conflict(new { mensaje = $"Ya existe un color con el código {codigo}" });
            }

            var color = new tintaColor
            {
                activo = true,
                registradoPor = usuario,
                fechaRegistro = DateTime.Now
            };
            AsignarDatos(color, dto);

            _context.tintaColor.Add(color);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // Respaldo del índice único CODIGO_TINTA_COLOR_UQ si otro usuario lo registró al mismo tiempo
                return Conflict(new { mensaje = $"Ya existe un color con el código {codigo}" });
            }

            return StatusCode(StatusCodes.Status201Created, new { idColor = color.idColor, message = "Color registrado." });
        }

        // PUT api/tintaColor/put/5
        [HttpPut("put/{id}")]
        public async Task<IActionResult> PutTintaColor(int id, UpdateTintaColorDto dto)
        {
            var error = ValidarColor(dto);
            if (error != null)
            {
                return BadRequest(new { mensaje = error });
            }
            if (dto.activo is not bool activo)
            {
                return BadRequest(new { mensaje = "activo es requerido" });
            }

            var usuario = await ObtenerUsuarioActivoAsync(dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = "usuario no existe o está inactivo" });
            }

            var color = await _context.tintaColor.FirstOrDefaultAsync(c => c.idColor == id);
            if (color == null)
            {
                return NotFound(new { mensaje = $"No se encontró el color con el id {id}" });
            }

            var codigo = dto.codigo!.Trim();
            if (await _context.tintaColor.AnyAsync(c => c.codigo == codigo && c.idColor != id))
            {
                return Conflict(new { mensaje = $"Ya existe un color con el código {codigo}" });
            }

            AsignarDatos(color, dto);
            color.activo = activo;
            color.actualizadoPor = usuario;
            color.fechaActualizacion = DateTime.Now;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                return Conflict(new { mensaje = $"Ya existe un color con el código {codigo}" });
            }

            return NoContent();
        }

        private static string? ValidarColor(AddTintaColorDto dto)
        {
            var codigo = dto.codigo?.Trim();
            if (string.IsNullOrEmpty(codigo))
            {
                return "codigo es requerido";
            }
            if (codigo.Length > MaxCodigo)
            {
                return $"codigo no puede exceder {MaxCodigo} caracteres";
            }
            if (dto.esPantone == null)
            {
                return "esPantone es requerido";
            }
            if (Limpiar(dto.nombre)?.Length > MaxNombre)
            {
                return $"nombre no puede exceder {MaxNombre} caracteres";
            }

            var hexadecimal = Limpiar(dto.hexadecimal);
            if (hexadecimal != null && !HexadecimalValido.IsMatch(hexadecimal))
            {
                return "hexadecimal debe tener el formato #RRGGBB";
            }

            if (!EsPorcentajeValido(dto.cmykC) || !EsPorcentajeValido(dto.cmykM)
                || !EsPorcentajeValido(dto.cmykY) || !EsPorcentajeValido(dto.cmykK))
            {
                return "Los valores CMYK deben estar entre 0 y 100";
            }

            return null;
        }

        // Se llama después de ValidarColor
        private static void AsignarDatos(tintaColor color, AddTintaColorDto dto)
        {
            color.codigo = dto.codigo!.Trim();
            color.nombre = Limpiar(dto.nombre);
            color.esPantone = dto.esPantone!.Value;
            color.hexadecimal = Limpiar(dto.hexadecimal)?.ToUpperInvariant();
            color.cmykC = dto.cmykC;
            color.cmykM = dto.cmykM;
            color.cmykY = dto.cmykY;
            color.cmykK = dto.cmykK;
            color.rgbR = dto.rgbR;
            color.rgbG = dto.rgbG;
            color.rgbB = dto.rgbB;
        }

        private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        private static bool EsPorcentajeValido(decimal? valor) => valor is null or (>= 0 and <= 100);

        private async Task<string?> ObtenerUsuarioActivoAsync(string? user)
        {
            var valor = user?.Trim();
            if (string.IsNullOrEmpty(valor))
            {
                return null;
            }

            return await _context.usuario
                .AsNoTracking()
                .Where(u => u.user == valor && u.status == true)
                .Select(u => u.user)
                .FirstOrDefaultAsync();
        }
    }
}
