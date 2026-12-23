using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Permisos;

namespace Sistema_Produccion_3_Backend.Filters
{
    /// <summary>
    /// Exige un permiso del rol del usuario autenticado:
    /// [RequierePermiso(29)] lectura del submódulo,
    /// [RequierePermiso(29, AccionPermiso.Editar)] acción del submódulo,
    /// [RequierePermiso(29, "confirmar_gira")] permiso específico (la clave se repite entre submódulos, por eso va con el submódulo).
    /// Se puede repetir (en la clase y en el método): hay que cumplir todos.
    /// Responde 401 sin usuario y 403 sin permiso.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class RequierePermisoAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public int IdSubModulo { get; }
        public AccionPermiso Accion { get; }
        public string? Clave { get; }

        public RequierePermisoAttribute(int idSubModulo, AccionPermiso accion = AccionPermiso.Leer)
        {
            IdSubModulo = idSubModulo;
            Accion = accion;
        }

        public RequierePermisoAttribute(int idSubModulo, string clave)
        {
            IdSubModulo = idSubModulo;
            Clave = clave;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var servicios = context.HttpContext.RequestServices;
            var usuario = servicios.GetRequiredService<IUsuarioActual>().User;
            if (string.IsNullOrEmpty(usuario))
            {
                context.Result = new UnauthorizedObjectResult(new { message = "Inicia sesión para continuar." });
                return;
            }

            var permisos = servicios.GetRequiredService<IPermisoService>();
            var ct = context.HttpContext.RequestAborted;
            var ok = Clave is null
                ? await permisos.TieneAccesoAsync(usuario, IdSubModulo, Accion, ct)
                : await permisos.TienePermisoEspecificoAsync(usuario, IdSubModulo, Clave, ct);
            if (ok) return;

            context.Result = new ObjectResult(new { message = "No tienes permiso para esta acción." }) { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}
