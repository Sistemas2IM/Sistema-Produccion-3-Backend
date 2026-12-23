using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Catalogo;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Logistica;
using Sistema_Produccion_3_Backend.Services.Permisos;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    public class catalogoLogisticaController : LogisticaControllerBase
    {
        private readonly ICatalogoLogisticaService _servicio;

        public catalogoLogisticaController(ICatalogoLogisticaService servicio) => _servicio = servicio;

        /// <summary>Todos los catálogos de Logística. Cualquier usuario con sesión (escritorio y móvil).</summary>
        [HttpGet("get")]
        public async Task<ActionResult<CatalogosLogisticaDto>> Get([FromQuery] bool incluirInactivos = false, CancellationToken ct = default) =>
            Ok(await _servicio.ObtenerAsync(incluirInactivos, ct));

        /// <summary>
        /// Una sola lista, para refrescar después de editar. {catalogo}: tiposGestion, subtipos, conceptosGasto, tiposIncidencia,
        /// motivosNoRealizada, checklist, vehiculos, motoristas, restriccion o parametros. Devuelve el mismo arreglo que esa
        /// propiedad en get. Catálogo desconocido: 404.
        /// </summary>
        [HttpGet("get/{catalogo}")]
        public async Task<IActionResult> GetCatalogo(string catalogo, [FromQuery] bool incluirInactivos = false, CancellationToken ct = default) =>
            Ok(await _servicio.ObtenerCatalogoAsync(catalogo, incluirInactivos, ct));

        /// <summary>{catalogo}: conceptosGasto, tiposIncidencia, motivosNoRealizada, checklist o subtipos.</summary>
        [HttpPost("post/{catalogo}")]
        [RequierePermiso(SubModuloLogistica.Vehiculos, AccionPermiso.Agregar)]
        public async Task<ActionResult<CatalogoCreateResponseDTO>> Post(string catalogo, AddCatalogoItemDto dto, CancellationToken ct)
        {
            var id = await _servicio.CrearItemAsync(catalogo, dto, ct);
            return StatusCode(StatusCodes.Status201Created, new CatalogoCreateResponseDTO { id = id, message = "Registro creado." });
        }

        [HttpPut("put/{catalogo}/{id:int}")]
        [RequierePermiso(SubModuloLogistica.Vehiculos, AccionPermiso.Editar)]
        public async Task<IActionResult> Put(string catalogo, int id, UpdateCatalogoItemDto dto, CancellationToken ct)
        {
            await _servicio.ActualizarItemAsync(catalogo, id, dto, ct);
            return NoContent();
        }
    }
}
