using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Logistica;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    public class giraIncidenciaController : LogisticaControllerBase
    {
        private readonly IAccionesMotoristaService _servicio;
        private readonly IIncidenciaGiraService _incidencias;
        private readonly IUsuarioActual _usuario;

        public giraIncidenciaController(IAccionesMotoristaService servicio, IIncidenciaGiraService incidencias, IUsuarioActual usuario)
        {
            _servicio = servicio;
            _incidencias = incidencias;
            _usuario = usuario;
        }

        /// <summary>Incidencia que reporta el motorista, de una parada o de toda la gira. Devuelve la gira actualizada.</summary>
        [HttpPost("post/{idGira:int}")]
        [RequierePermiso(SubModuloLogistica.RutaMotorista, PermisoLogistica.RegistrarResultado)]
        public async Task<ActionResult<GiraMotoristaDto>> Post(int idGira, AddIncidenciaGiraDto dto, CancellationToken ct) =>
            Ok(await _servicio.ReportarIncidenciaAsync(idGira, dto, _usuario.Requerido(), ct));

        /// <summary>Lista con filtros (idEstado, idTipoIncidencia, idGira, desde, hasta), la más reciente primero.</summary>
        [HttpGet("get")]
        [RequierePermiso(SubModuloLogistica.Incidencias)]
        public async Task<ActionResult<List<IncidenciaGiraListaDto>>> Get([FromQuery] FiltroIncidenciasDto filtro, CancellationToken ct) =>
            Ok(await _incidencias.ListarAsync(filtro, ct));

        /// <summary>Detalle. La bitácora solo viene con ver_logs.</summary>
        [HttpGet("get/{idIncidencia:int}")]
        [RequierePermiso(SubModuloLogistica.Incidencias)]
        public async Task<ActionResult<IncidenciaGiraDto>> GetById(int idIncidencia, CancellationToken ct)
        {
            var incidencia = await _incidencias.ObtenerAsync(idIncidencia, _usuario.Requerido(), ct);
            return incidencia is null ? NotFound(new { message = "La incidencia no existe." }) : Ok(incidencia);
        }

        /// <summary>Avanza el estado. Con el estado actual, solo agrega el comentario.</summary>
        [HttpPut("put/{idIncidencia:int}/estado")]
        [RequierePermiso(SubModuloLogistica.Incidencias, PermisoLogistica.GestionarEstado)]
        public async Task<IActionResult> PutEstado(int idIncidencia, CambioEstadoIncidenciaDto dto, CancellationToken ct)
        {
            await _incidencias.CambiarEstadoAsync(idIncidencia, dto, _usuario.Requerido(), ct);
            return Ok(new { message = "Incidencia actualizada." });
        }
    }
}
