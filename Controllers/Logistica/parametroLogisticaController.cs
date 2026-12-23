using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Catalogo;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Logistica;
using Sistema_Produccion_3_Backend.Services.Permisos;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    public class parametroLogisticaController : LogisticaControllerBase
    {
        private readonly ICatalogoLogisticaService _servicio;
        private readonly IUsuarioActual _usuario;

        public parametroLogisticaController(ICatalogoLogisticaService servicio, IUsuarioActual usuario)
        {
            _servicio = servicio;
            _usuario = usuario;
        }

        /// <summary>Actualiza parámetros existentes. La lectura va en catalogoLogistica/get (parametros).</summary>
        [HttpPut("put")]
        [RequierePermiso(SubModuloLogistica.Vehiculos, AccionPermiso.Editar)]
        public async Task<IActionResult> Put(List<ParametroValorDto> parametros, CancellationToken ct)
        {
            await _servicio.ActualizarParametrosAsync(parametros, _usuario.Requerido(), ct);
            return NoContent();
        }
    }
}
