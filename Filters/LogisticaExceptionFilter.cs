using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sistema_Produccion_3_Backend.Services.Anexos;
using Sistema_Produccion_3_Backend.Services.Logistica;

namespace Sistema_Produccion_3_Backend.Filters
{
    /// <summary>
    /// Solo para los controladores de Logística (vía LogisticaControllerBase).
    /// Respuesta { message } como el resto del sistema; lo inesperado se registra y responde 500 sin detalle.
    /// </summary>
    public class LogisticaExceptionFilter : IExceptionFilter
    {
        private readonly ILogger<LogisticaExceptionFilter> _logger;

        public LogisticaExceptionFilter(ILogger<LogisticaExceptionFilter> logger) => _logger = logger;

        public void OnException(ExceptionContext context)
        {
            var (estado, mensaje) = context.Exception switch
            {
                LogisticaNoEncontradoException e => (StatusCodes.Status404NotFound, e.Message),
                LogisticaConflictoException e => (StatusCodes.Status409Conflict, e.Message),
                LogisticaProhibidoException e => (StatusCodes.Status403Forbidden, e.Message),
                LogisticaReglaException e => (StatusCodes.Status422UnprocessableEntity, e.Message),
                AnexoInvalidoException e => (StatusCodes.Status400BadRequest, e.Message),
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Inicia sesión para continuar."),
                OperationCanceledException when context.HttpContext.RequestAborted.IsCancellationRequested
                    => (499, "Petición cancelada."),
                _ => (StatusCodes.Status500InternalServerError, "Ocurrió un error inesperado. Intenta de nuevo.")
            };

            if (estado == StatusCodes.Status500InternalServerError)
                _logger.LogError(context.Exception, "Error no controlado en {Ruta}", context.HttpContext.Request.Path);

            object cuerpo = context.Exception is LogisticaBloqueosException b
                ? new { message = mensaje, bloqueos = b.Bloqueos }
                : new { message = mensaje };
            context.Result = new ObjectResult(cuerpo) { StatusCode = estado };
            context.ExceptionHandled = true;
        }
    }
}
