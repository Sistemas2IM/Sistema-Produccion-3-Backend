using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Logistica;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    [RequierePermiso(SubModuloLogistica.GirasRuta, PermisoLogistica.VerLogs)]
    public class bitacoraGiraController : LogisticaControllerBase
    {
        private readonly IGiraRutaService _servicio;

        public bitacoraGiraController(IGiraRutaService servicio) => _servicio = servicio;

        /// <summary>Eventos de la gira, del más antiguo al más reciente.</summary>
        [HttpGet("get/gira/{idGira:int}")]
        public async Task<ActionResult<List<BitacoraGiraDto>>> GetPorGira(int idGira, CancellationToken ct) =>
            Ok(await _servicio.ListarBitacoraAsync(idGira, ct));
    }
}
