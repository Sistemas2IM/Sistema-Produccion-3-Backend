using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gestion;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Logistica;
using Sistema_Produccion_3_Backend.Services.Permisos;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    public class gestionLogisticaController : LogisticaControllerBase
    {
        private readonly IGestionLogisticaService _servicio;
        private readonly IUsuarioActual _usuario;

        public gestionLogisticaController(IGestionLogisticaService servicio, IUsuarioActual usuario)
        {
            _servicio = servicio;
            _usuario = usuario;
        }

        /// <summary>Lista con filtros (idEstado, idTipoGestion, modalidadSalida, desde, hasta, texto).</summary>
        [HttpGet("get")]
        [RequierePermiso(SubModuloLogistica.Gestiones)]
        public async Task<ActionResult<List<GestionLogisticaListaDto>>> Get([FromQuery] FiltroGestionesDto filtro, CancellationToken ct) =>
            Ok(await _servicio.ListarAsync(filtro, ct));

        /// <summary>
        /// Gestiones pendientes para armar giras. Lectura de Giras de ruta: todas. Solo lectura de Traslados: los traslados.
        /// El permiso se revisa en el servicio.
        /// </summary>
        [HttpGet("get/pendientes")]
        public async Task<ActionResult<List<GestionLogisticaListaDto>>> GetPendientes(CancellationToken ct) =>
            Ok(await _servicio.ListarPendientesAsync(_usuario.Requerido(), ct));

        [HttpGet("get/{id:int}")]
        [RequierePermiso(SubModuloLogistica.Gestiones)]
        public async Task<ActionResult<GestionLogisticaDto>> GetById(int id, CancellationToken ct)
        {
            var gestion = await _servicio.ObtenerAsync(id, ct);
            return gestion is null ? NotFound(new { message = "La gestión no existe." }) : Ok(gestion);
        }

        /// <summary>Sin documento SAP (capturaManual) pide además el permiso específico captura_manual.</summary>
        [HttpPost("post")]
        [RequierePermiso(SubModuloLogistica.Gestiones, AccionPermiso.Agregar)]
        public async Task<ActionResult<GestionCreateResponseDTO>> Post(AddGestionLogisticaDto dto, CancellationToken ct)
        {
            var (id, codigo, mensaje) = await _servicio.CrearAsync(dto, _usuario.Requerido(), ct);
            return CreatedAtAction(nameof(GetById), new { id },
                new GestionCreateResponseDTO { idGestion = id, codigo = codigo, message = mensaje });
        }

        [HttpPut("put/{id:int}")]
        [RequierePermiso(SubModuloLogistica.Gestiones, AccionPermiso.Editar)]
        public async Task<IActionResult> Put(int id, UpdateGestionLogisticaDto dto, CancellationToken ct)
        {
            await _servicio.ActualizarAsync(id, dto, _usuario.Requerido(), ct);
            return NoContent();
        }

        [HttpPut("put/{id:int}/cancelar")]
        [RequierePermiso(SubModuloLogistica.Gestiones, PermisoLogistica.CancelarGestion)]
        public async Task<IActionResult> PutCancelar(int id, CancelarGestionDto dto, CancellationToken ct)
        {
            await _servicio.CancelarAsync(id, dto, _usuario.Requerido(), ct);
            return NoContent();
        }

        /// <summary>Devuelve una gestión no realizada a pendientes. El permiso es de Giras de ruta.</summary>
        [HttpPut("put/{id:int}/reintentar")]
        [RequierePermiso(SubModuloLogistica.GirasRuta, PermisoLogistica.ReintentarGestion)]
        public async Task<IActionResult> PutReintentar(int id, ReintentarGestionDto dto, CancellationToken ct)
        {
            await _servicio.ReintentarAsync(id, dto, _usuario.Requerido(), ct);
            return NoContent();
        }
    }
}
