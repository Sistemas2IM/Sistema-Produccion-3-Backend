using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Logistica;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    public class giraGastoController : LogisticaControllerBase
    {
        private readonly IAccionesMotoristaService _servicio;
        private readonly IUsuarioActual _usuario;

        public giraGastoController(IAccionesMotoristaService servicio, IUsuarioActual usuario)
        {
            _servicio = servicio;
            _usuario = usuario;
        }

        /// <summary>Gasto de ruta pagado con caja chica. Devuelve la gira actualizada.</summary>
        [HttpPost("post/{idGira:int}")]
        [RequierePermiso(SubModuloLogistica.RutaMotorista, PermisoLogistica.RegistrarResultado)]
        public async Task<ActionResult<GiraMotoristaDto>> Post(int idGira, AddGastoGiraDto dto, CancellationToken ct) =>
            Ok(await _servicio.AgregarGastoAsync(idGira, dto, _usuario.Requerido(), ct));
    }
}
