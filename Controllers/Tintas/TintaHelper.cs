using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    // Ids de estadosReporte del módulo (tipoReporte 16 requerimiento, 17 intento, 18 solicitud a bodega)
    public static class TintaEstados
    {
        public const int TipoReporteRequerimiento = 16;

        public const int RequerimientoPendiente = 37;
        public const int RequerimientoCerrada = 45;
        public const int RequerimientoCancelada = 47;

        public const int SolicitudEntregada = 55;
    }

    // Ids de tipoEventoBitacora que usa la bitácora de requerimientos de tinta
    public static class TintaEventos
    {
        public const int Creacion = 1;
    }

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

        // Carga el requerimiento (con seguimiento) y bloquea su fila hasta el commit: dos acciones sobre
        // el mismo requerimiento se serializan aquí y la segunda ve el estado que dejó la primera.
        // Debe llamarse dentro de una transacción.
        public static Task<tintaRequerimiento?> BloquearRequerimientoAsync(base_nuevaContext context, int idRequerimiento) =>
            context.tintaRequerimiento
                .FromSqlInterpolated($"SELECT * FROM tintaRequerimiento WITH (UPDLOCK, HOLDLOCK) WHERE idRequerimiento = {idRequerimiento}")
                .FirstOrDefaultAsync();

        // Texto vacío o solo espacios se guarda como null
        public static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        // procesoImpresora guarda los pliegos como texto
        public static decimal? ConvertirPliegos(string? texto) =>
            decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out var pliegos) ? pliegos : null;

        // material.idMaterial usa otra intercalación (SQL_Latin1_General_CP1_CI_AS) que procesoOf.idMaterial,
        // por eso se consulta aparte forzando la de la base
        public static async Task<Dictionary<string, string>> ObtenerNombresMaterialAsync(base_nuevaContext context, IEnumerable<string?> idsMaterial)
        {
            var ids = idsMaterial
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!)
                .Distinct()
                .ToList();

            if (ids.Count == 0)
            {
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            return (await context.material
                    .AsNoTracking()
                    .Where(m => ids.Contains(EF.Functions.Collate(m.idMaterial, "Modern_Spanish_CI_AS")))
                    .Select(m => new { m.idMaterial, m.nombreMaterial })
                    .ToListAsync())
                .GroupBy(m => m.idMaterial, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().nombreMaterial, StringComparer.OrdinalIgnoreCase);
        }
    }
}
