using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Sistema_Produccion_3_Backend.Filters;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    /// <summary>
    /// Base de los controladores de Logística: exige el token (JWT) y convierte los errores esperados
    /// en 404, 409 y 422. Cada controlador agrega su [RequierePermiso].
    /// </summary>
    [ApiController]
    [Authorize]
    [TypeFilter(typeof(LogisticaExceptionFilter))]
    public abstract class LogisticaControllerBase : ControllerBase
    {
        private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web);

        /// <summary>
        /// Lee y valida el campo "datos" (JSON) de un multipart, que la validación automática no alcanza.
        /// null si hay errores (también los que ya estén en ModelState): responder con DatosInvalidos().
        /// </summary>
        protected async Task<T?> LeerDatosAsync<T>(string? datos, CancellationToken ct) where T : class
        {
            T? dto = null;
            try { if (!string.IsNullOrWhiteSpace(datos)) dto = JsonSerializer.Deserialize<T>(datos, OpcionesJson); }
            catch (JsonException) { /* se informa abajo */ }

            if (dto is null)
                ModelState.AddModelError("datos", "Los datos enviados no son un JSON válido.");
            else
                foreach (var e in (await HttpContext.RequestServices.GetRequiredService<IValidator<T>>().ValidateAsync(dto, ct)).Errors)
                    ModelState.AddModelError(e.PropertyName, e.ErrorMessage);

            return ModelState.IsValid ? dto : null;
        }

        /// <summary>Mismo formato de error que la validación automática: { message, errors }.</summary>
        protected ActionResult DatosInvalidos() =>
            (ActionResult)HttpContext.RequestServices.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value
                .InvalidModelStateResponseFactory(ControllerContext);
    }
}
