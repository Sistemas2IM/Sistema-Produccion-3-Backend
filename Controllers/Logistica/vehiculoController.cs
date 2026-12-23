using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Vehiculo;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Logistica;
using Sistema_Produccion_3_Backend.Services.Permisos;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    [RequierePermiso(SubModuloLogistica.Vehiculos)]
    public class vehiculoController : LogisticaControllerBase
    {
        private readonly IVehiculoService _servicio;
        private readonly IUsuarioActual _usuario;

        public vehiculoController(IVehiculoService servicio, IUsuarioActual usuario)
        {
            _servicio = servicio;
            _usuario = usuario;
        }

        [HttpGet("get")]
        public async Task<ActionResult<List<VehiculoDto>>> Get(CancellationToken ct) =>
            Ok(await _servicio.ListarAsync(ct));

        [HttpGet("get/{id:int}")]
        public async Task<ActionResult<VehiculoDto>> GetById(int id, CancellationToken ct)
        {
            var vehiculo = await _servicio.ObtenerAsync(id, ct);
            return vehiculo is null ? NotFound(new { message = "El vehículo no existe." }) : Ok(vehiculo);
        }

        [HttpPost("post")]
        [RequierePermiso(SubModuloLogistica.Vehiculos, AccionPermiso.Agregar)]
        public async Task<ActionResult<VehiculoCreateResponseDTO>> Post(AddVehiculoDto dto, CancellationToken ct)
        {
            var id = await _servicio.CrearAsync(dto, _usuario.Requerido(), ct);
            return CreatedAtAction(nameof(GetById), new { id },
                new VehiculoCreateResponseDTO { idVehiculo = id, message = "Vehículo registrado." });
        }

        [HttpPut("put/{id:int}")]
        [RequierePermiso(SubModuloLogistica.Vehiculos, AccionPermiso.Editar)]
        public async Task<IActionResult> Put(int id, UpdateVehiculoDto dto, CancellationToken ct)
        {
            await _servicio.ActualizarAsync(id, dto, _usuario.Requerido(), ct);
            return NoContent();
        }
    }
}
