using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    public static class TintaHelper
    {
        public const string MensajeUsuarioInvalido = "usuario no existe o está inactivo";

        // Devuelve el user si existe y está activo; si no, null
        public static async Task<string?> ObtenerUsuarioActivoAsync(base_nuevaContext context, string? user)
        {
            var valor = user?.Trim();
            if (string.IsNullOrEmpty(valor))
            {
                return null;
            }

            return await context.usuario
                .AsNoTracking()
                .Where(u => u.user == valor && u.status == true)
                .Select(u => u.user)
                .FirstOrDefaultAsync();
        }

        // Texto vacío o solo espacios se guarda como null
        public static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }
}
