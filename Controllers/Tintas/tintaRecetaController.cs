using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaRecetaController : ControllerBase
    {
        private readonly base_nuevaContext _context;

        public tintaRecetaController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaReceta/get?buscar=186&idMaterial=0200300482&soloActivas=true
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaRecetaListaDto>>> GetTintaReceta(
            [FromQuery] string? buscar,
            [FromQuery] string? idMaterial,
            [FromQuery] bool soloActivas = true)
        {
            var recetas = _context.tintaReceta.AsNoTracking();

            if (soloActivas)
            {
                recetas = recetas.Where(r => r.activa);
            }

            if (TintaHelper.Limpiar(buscar) is string texto)
            {
                recetas = recetas.Where(r => r.codigo.Contains(texto)
                    || r.idColorNavigation.codigo.Contains(texto)
                    || r.idColorNavigation.nombre.Contains(texto));
            }

            if (TintaHelper.Limpiar(idMaterial) is string material)
            {
                recetas = recetas.Where(r => r.tintaRecetaVersion.Any(v => v.idMaterial == material));
            }

            var resultado = await recetas
                .OrderBy(r => r.codigo)
                .Select(r => new TintaRecetaListaDto
                {
                    idReceta = r.idReceta,
                    codigo = r.codigo,
                    activa = r.activa,
                    color = new TintaRequerimientoColorDto
                    {
                        idColor = r.idColor,
                        codigo = r.idColorNavigation.codigo,
                        hexadecimal = r.idColorNavigation.hexadecimal
                    },
                    // La vigente es la versión activa más reciente
                    versionVigente = r.tintaRecetaVersion
                        .Where(v => v.activa)
                        .OrderByDescending(v => v.numero)
                        .Select(v => new TintaRecetaVersionVigenteDto
                        {
                            idRecetaVersion = v.idRecetaVersion,
                            numero = v.numero,
                            idMaterial = v.idMaterial,
                            nombreMaterial = v.idMaterialNavigation.nombreMaterial,
                            fechaRegistro = v.fechaRegistro,
                            componentes = v.tintaRecetaComponente
                                .OrderBy(c => c.idRecetaComponente)
                                .Select(c => new TintaRecetaComponenteListaDto
                                {
                                    idTintaBase = c.idTintaBase,
                                    descripcion = c.idTintaBaseNavigation.descripcion,
                                    gramosBase = c.gramosBase
                                })
                                .ToList()
                        })
                        .FirstOrDefault(),
                    totalVersiones = r.tintaRecetaVersion.Count,
                    materiales = r.tintaRecetaVersion
                        .Where(v => v.idMaterial != null)
                        .Select(v => v.idMaterialNavigation.nombreMaterial)
                        .Distinct()
                        .ToList(),
                    fechaCreacion = r.fechaRegistro,
                    totalOfs = _context.tintaRequerimiento
                        .Where(q => !q.archivado && q.idRecetaVersion != null && q.idRecetaVersionNavigation.idReceta == r.idReceta)
                        .Select(q => q.oF)
                        .Distinct()
                        .Count(),
                    ultimaOf = _context.tintaRequerimiento
                        .Where(q => !q.archivado && q.idRecetaVersion != null && q.idRecetaVersionNavigation.idReceta == r.idReceta)
                        .OrderByDescending(q => q.fechaRegistro)
                        .Select(q => (int?)q.oF)
                        .FirstOrDefault()
                })
                .AsSplitQuery()
                .ToListAsync();

            return Ok(resultado);
        }
    }
}
