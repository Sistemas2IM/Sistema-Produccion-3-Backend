using System.Security.Claims;

namespace Sistema_Produccion_3_Backend.Services.Comun
{
    /// <summary>
    /// Usuario de la petición, tomado del token (ClaimTypes.NameIdentifier).
    /// Nunca se toma de la URL ni del cuerpo.
    /// </summary>
    public interface IUsuarioActual
    {
        string? User { get; }
        bool Autenticado { get; }
        /// <summary>Devuelve el usuario o lanza UnauthorizedAccessException si la petición no trae token.</summary>
        string Requerido();
    }

    public class UsuarioActual : IUsuarioActual
    {
        private readonly IHttpContextAccessor _accessor;

        public UsuarioActual(IHttpContextAccessor accessor) => _accessor = accessor;

        public string? User =>
            _accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? _accessor.HttpContext?.User.FindFirstValue("nameid"); // por si el JWT no se mapea

        public bool Autenticado => !string.IsNullOrEmpty(User);

        public string Requerido() =>
            User ?? throw new UnauthorizedAccessException("La petición no trae un usuario autenticado.");
    }
}
