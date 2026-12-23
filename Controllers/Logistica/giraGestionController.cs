using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Logistica;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    /// <summary>Paradas de la gira, registradas por el motorista. Todas devuelven la gira actualizada.</summary>
    [Route("api/[controller]")]
    [RequierePermiso(SubModuloLogistica.RutaMotorista, PermisoLogistica.RegistrarResultado)]
    public class giraGestionController : LogisticaControllerBase
    {
        private readonly IAccionesMotoristaService _servicio;
        private readonly IUsuarioActual _usuario;

        public giraGestionController(IAccionesMotoristaService servicio, IUsuarioActual usuario)
        {
            _servicio = servicio;
            _usuario = usuario;
        }

        [HttpPut("put/{idGira:int}/{idGiraGestion:int}/llegada")]
        public async Task<ActionResult<GiraMotoristaDto>> PutLlegada(int idGira, int idGiraGestion, LlegadaDto dto, CancellationToken ct) =>
            Ok(await _servicio.RegistrarLlegadaAsync(idGira, idGiraGestion, dto, _usuario.Requerido(), ct));

        [HttpPut("put/{idGira:int}/{idGiraGestion:int}/verificarDocumento")]
        public async Task<ActionResult<GiraMotoristaDto>> PutVerificarDocumento(int idGira, int idGiraGestion, VerificarDocumentoDto dto, CancellationToken ct) =>
            Ok(await _servicio.VerificarDocumentoAsync(idGira, idGiraGestion, dto, _usuario.Requerido(), ct));

        /// <summary>multipart/form-data: "datos" (JSON de ResultadoParadaDto) y "firma" o "foto" si se realizó.</summary>
        [HttpPut("put/{idGira:int}/{idGiraGestion:int}/resultado")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<GiraMotoristaDto>> PutResultado(int idGira, int idGiraGestion,
            [FromForm] string? datos, IFormFile? firma, IFormFile? foto, CancellationToken ct)
        {
            var dto = await LeerDatosAsync<ResultadoParadaDto>(datos, ct);
            return dto is null
                ? DatosInvalidos()
                : Ok(await _servicio.RegistrarResultadoAsync(idGira, idGiraGestion, dto, firma, foto, _usuario.Requerido(), ct));
        }
    }
}
