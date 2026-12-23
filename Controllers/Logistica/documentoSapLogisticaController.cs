using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gestion;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Logistica;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    [RequierePermiso(SubModuloLogistica.Gestiones)]
    public class documentoSapLogisticaController : LogisticaControllerBase
    {
        private readonly IDocumentoSapLogisticaService _servicio;

        public documentoSapLogisticaController(IDocumentoSapLogisticaService servicio) => _servicio = servicio;

        /// <summary>
        /// Busca un documento de SAP por su número (DocNum). objType: 13 factura, 15 nota de remisión,
        /// 22 orden de compra, 67 transferencia de stock, 1250000001 solicitud de traslado.
        /// Devuelve [] si no existe; puede traer más de uno. gestionVinculada avisa si ya está en otra gestión activa.
        /// </summary>
        [HttpGet("get/buscar")]
        public async Task<ActionResult<List<DocumentoSapLogisticaDto>>> Buscar([FromQuery] int objType, [FromQuery] string? numero, CancellationToken ct) =>
            Ok(await _servicio.BuscarAsync(objType, numero, ct));
    }
}
