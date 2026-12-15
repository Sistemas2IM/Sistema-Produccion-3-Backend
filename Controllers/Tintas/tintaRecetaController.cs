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

        // GET api/tintaReceta/get/41
        [HttpGet("get/{id:int}")]
        public async Task<ActionResult<TintaRecetaDetalleDto>> GetTintaRecetaDetalle(int id)
        {
            var receta = await ObtenerDetalleAsync(_context.tintaReceta.Where(r => r.idReceta == id));
            if (receta == null)
            {
                return NotFound(new { mensaje = $"No se encontró la receta con el id {id}" });
            }

            return Ok(receta);
        }

        // GET api/tintaReceta/get/color/12
        [HttpGet("get/color/{idColor:int}")]
        public async Task<ActionResult<TintaRecetaDetalleDto>> GetTintaRecetaPorColor(int idColor)
        {
            if (!await _context.tintaColor.AnyAsync(c => c.idColor == idColor))
            {
                return NotFound(new { mensaje = $"No se encontró el color con el id {idColor}" });
            }

            // Hay una receta por color (COLOR_TINTA_RECETA_UQ); 204 si el color todavía no tiene
            var receta = await ObtenerDetalleAsync(_context.tintaReceta.Where(r => r.idColor == idColor));
            if (receta == null)
            {
                return NoContent();
            }

            return Ok(receta);
        }

        // Receta con todas sus versiones y las OF donde se usó (formato de T19, también lo devuelve T20)
        private async Task<TintaRecetaDetalleDto?> ObtenerDetalleAsync(IQueryable<tintaReceta> filtro)
        {
            var receta = await filtro
                .AsNoTracking()
                .Select(r => new TintaRecetaDetalleDto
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
                    versiones = r.tintaRecetaVersion
                        .OrderByDescending(v => v.numero)
                        .Select(v => new TintaRecetaVersionDetalleDto
                        {
                            idRecetaVersion = v.idRecetaVersion,
                            numero = v.numero,
                            activa = v.activa,
                            idMaterial = v.idMaterial,
                            nombreMaterial = v.idMaterialNavigation.nombreMaterial,
                            cieL = v.cieL,
                            cieA = v.cieA,
                            cieB = v.cieB,
                            nota = v.nota,
                            registradoPor = v.registradoPor,
                            nombreRegistradoPor = v.registradoPor == null ? null : v.registradoPorNavigation.nombres + " " + v.registradoPorNavigation.apellidos,
                            fechaRegistro = v.fechaRegistro,
                            intentoOrigen = v.idIntento == null ? null : new TintaRecetaIntentoOrigenDto
                            {
                                idIntento = v.idIntentoNavigation.idIntento,
                                idRequerimiento = v.idIntentoNavigation.idRequerimiento,
                                oF = v.idIntentoNavigation.idRequerimientoNavigation.oF,
                                deltaE = v.idIntentoNavigation.deltaE,
                                formulador = v.idIntentoNavigation.formulador,
                                nombreFormulador = v.idIntentoNavigation.formulador == null
                                    ? null
                                    : v.idIntentoNavigation.formuladorNavigation.nombres + " " + v.idIntentoNavigation.formuladorNavigation.apellidos,
                                evaluadoPor = v.idIntentoNavigation.evaluadoPor,
                                nombreEvaluadoPor = v.idIntentoNavigation.evaluadoPor == null
                                    ? null
                                    : v.idIntentoNavigation.evaluadoPorNavigation.nombres + " " + v.idIntentoNavigation.evaluadoPorNavigation.apellidos
                            },
                            componentes = v.tintaRecetaComponente
                                .OrderBy(c => c.idRecetaComponente)
                                .Select(c => new TintaDetalleRecetaComponenteDto
                                {
                                    idTintaBase = c.idTintaBase,
                                    itemCodeSap = c.idTintaBaseNavigation.itemCodeSap,
                                    descripcion = c.idTintaBaseNavigation.descripcion,
                                    gramosBase = c.gramosBase
                                })
                                .ToList()
                        })
                        .ToList()
                })
                .AsSplitQuery()
                .FirstOrDefaultAsync();

            if (receta == null)
            {
                return null;
            }

            // Requerimientos (no archivados) que usaron alguna versión de la receta, del más reciente al más antiguo
            var idReceta = receta.idReceta;
            receta.ofs = await _context.tintaRequerimiento
                .AsNoTracking()
                .Where(q => !q.archivado && q.idRecetaVersion != null && q.idRecetaVersionNavigation.idReceta == idReceta)
                .OrderByDescending(q => q.fechaRegistro)
                .ThenByDescending(q => q.idRequerimiento)
                .Select(q => new TintaRecetaOfDto
                {
                    idRequerimiento = q.idRequerimiento,
                    oF = q.oF,
                    clienteOf = q.oFNavigation.clienteOf,
                    productoOf = q.oFNavigation.productoOf,
                    idRecetaVersion = q.idRecetaVersion,
                    numeroVersion = q.idRecetaVersionNavigation.numero,
                    idEstado = q.idEstado,
                    nombreEstado = q.idEstadoNavigation.nombreEstado,
                    fechaRegistro = q.fechaRegistro
                })
                .ToListAsync();

            return receta;
        }
    }
}
