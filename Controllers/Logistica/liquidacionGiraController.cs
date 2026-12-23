using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Logistica;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    public class liquidacionGiraController : LogisticaControllerBase
    {
        private readonly ILiquidacionGiraService _servicio;
        private readonly IUsuarioActual _usuario;

        public liquidacionGiraController(ILiquidacionGiraService servicio, IUsuarioActual usuario)
        {
            _servicio = servicio;
            _usuario = usuario;
        }

        /// <summary>Esperado (calculado) y recibido.</summary>
        [HttpGet("get/gira/{idGira:int}")]
        [RequierePermiso(SubModuloLogistica.GirasRuta)]
        public async Task<ActionResult<DetalleLiquidacionDto>> Get(int idGira, CancellationToken ct)
        {
            var detalle = await _servicio.ObtenerAsync(idGira, _usuario.Requerido(), ct);
            return detalle is null ? NotFound(new { message = "La gira no existe." }) : Ok(detalle);
        }

        /// <summary>Pendiente de liquidación → En revisión. También corrige la recepción mientras no esté revisada.</summary>
        [HttpPut("put/{idGira:int}/recepcion")]
        [RequierePermiso(SubModuloLogistica.GirasRuta, PermisoLogistica.RecibirValores)]
        public async Task<IActionResult> PutRecepcion(int idGira, RecepcionValoresDto dto, CancellationToken ct) =>
            Ok(new { message = await _servicio.RecibirAsync(idGira, dto, _usuario.Requerido(), ct) });

        [HttpPut("put/{idGira:int}/revision")]
        [RequierePermiso(SubModuloLogistica.GirasRuta, PermisoLogistica.RevisarLiquidacion)]
        public async Task<IActionResult> PutRevision(int idGira, CancellationToken ct) =>
            Ok(new { message = await _servicio.RevisarAsync(idGira, _usuario.Requerido(), ct) });

        /// <summary>En revisión → Cerrada.</summary>
        [HttpPut("put/{idGira:int}/autorizacion")]
        [RequierePermiso(SubModuloLogistica.GirasRuta, PermisoLogistica.AutorizarLiquidacion)]
        public async Task<IActionResult> PutAutorizacion(int idGira, CancellationToken ct) =>
            Ok(new { message = await _servicio.AutorizarAsync(idGira, _usuario.Requerido(), ct) });
    }
}
