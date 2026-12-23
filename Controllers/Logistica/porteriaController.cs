using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Logistica;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    public class porteriaController : LogisticaControllerBase
    {
        private const string PrefijoFoto = "foto_";

        private readonly IPorteriaService _servicio;
        private readonly IUsuarioActual _usuario;

        public porteriaController(IPorteriaService servicio, IUsuarioActual usuario)
        {
            _servicio = servicio;
            _usuario = usuario;
        }

        /// <summary>Giras confirmadas que salen hoy.</summary>
        [HttpGet("get/hoy")]
        [RequierePermiso(SubModuloLogistica.Porteria)]
        public async Task<ActionResult<List<GiraPorteriaListaDto>>> GetHoy(CancellationToken ct) =>
            Ok(await _servicio.ListarHoyAsync(ct));

        /// <summary>Datos de la gira para revisarla. El id sale del QR (NEXO:GIRA:id), del número escrito o de la lista.</summary>
        [HttpGet("get/gira/{id:int}")]
        [RequierePermiso(SubModuloLogistica.Porteria)]
        public async Task<ActionResult<GiraPorteriaDto>> GetGira(int id, CancellationToken ct)
        {
            var gira = await _servicio.ObtenerAsync(id, ct);
            return gira is null ? NotFound(new { message = "La gira no existe." }) : Ok(gira);
        }

        /// <summary>
        /// multipart/form-data: "datos" (JSON de AutorizarSalidaDto), "firma" (imagen) y una "foto_{idItem}" por cada falla.
        /// </summary>
        [HttpPost("post/{id:int}/autorizar")]
        [Consumes("multipart/form-data")]
        [RequierePermiso(SubModuloLogistica.Porteria, PermisoLogistica.AutorizarSalida)]
        public async Task<ActionResult<AutorizarSalidaResponseDTO>> PostAutorizar(
            int id, [FromForm] string? datos, IFormFile? firma, CancellationToken ct)
        {
            if (firma is null) ModelState.AddModelError("firma", "Falta la firma del vigilante.");
            var dto = await LeerDatosAsync<AutorizarSalidaDto>(datos, ct);
            if (dto is null) return DatosInvalidos();

            var fotos = new Dictionary<int, IFormFile>();
            foreach (var archivo in Request.Form.Files)
                if (archivo.Name.StartsWith(PrefijoFoto, StringComparison.Ordinal)
                    && int.TryParse(archivo.Name.AsSpan(PrefijoFoto.Length), out var idItem))
                    fotos[idItem] = archivo;

            return Ok(await _servicio.AutorizarAsync(id, dto, firma!, fotos, _usuario.Requerido(), ct));
        }
    }
}
