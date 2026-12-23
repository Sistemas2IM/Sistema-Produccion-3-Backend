using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Catalogo;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Logistica;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    public class restriccionCirculacionController : LogisticaControllerBase
    {
        private readonly ICatalogoLogisticaService _servicio;

        public restriccionCirculacionController(ICatalogoLogisticaService servicio) => _servicio = servicio;

        /// <summary>Reemplaza todas las franjas. La lectura va en catalogoLogistica/get (restriccion).</summary>
        [HttpPut("put")]
        [RequierePermiso(SubModuloLogistica.Vehiculos)]
        [RequierePermiso(SubModuloLogistica.Vehiculos, PermisoLogistica.ConfigurarRestriccion)]
        public async Task<IActionResult> Put(List<RestriccionFranjaDto> franjas, CancellationToken ct)
        {
            await _servicio.ReemplazarRestriccionAsync(franjas, ct);
            return NoContent();
        }
    }
}
