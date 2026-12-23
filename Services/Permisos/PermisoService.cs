using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Services.Permisos
{
    public class PermisoService : IPermisoService
    {
        private static readonly TimeSpan DuracionCache = TimeSpan.FromMinutes(5);

        private readonly base_nuevaContext _context;
        private readonly IMemoryCache _cache;

        public PermisoService(base_nuevaContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<bool> TieneAccesoAsync(string user, int idSubModulo, AccionPermiso accion, CancellationToken ct = default)
        {
            var permisos = await ObtenerAsync(user, ct);
            if (!permisos.PorSubModulo.TryGetValue(idSubModulo, out var p)) return false;

            return accion switch
            {
                AccionPermiso.Leer => p.canRead,
                AccionPermiso.Agregar => p.canAdd,
                AccionPermiso.Editar => p.canEdit,
                AccionPermiso.Eliminar => p.canDelete,
                _ => false
            };
        }

        public async Task<bool> TienePermisoEspecificoAsync(string user, int idSubModulo, string clave, CancellationToken ct = default)
        {
            var permisos = await ObtenerAsync(user, ct);
            return permisos.Especificos.Contains((idSubModulo, clave));
        }

        private async Task<PermisosUsuario> ObtenerAsync(string user, CancellationToken ct)
        {
            var claveCache = $"permisos:{user}";
            if (_cache.TryGetValue(claveCache, out PermisosUsuario? enCache) && enCache is not null)
                return enCache;

            var idRol = await _context.usuario.AsNoTracking()
                .Where(u => u.user == user && u.status == true)
                .Select(u => u.idRol)
                .FirstOrDefaultAsync(ct);

            var resultado = PermisosUsuario.Vacio;

            if (idRol is not null)
            {
                var porSubModulo = await _context.permiso.AsNoTracking()
                    .Where(p => p.idRol == idRol && p.idSubModulo != null)
                    .Select(p => new
                    {
                        idSubModulo = p.idSubModulo!.Value,
                        p.canRead, p.canAdd, p.canEdit, p.canDelete
                    })
                    .ToListAsync(ct);

                var especificos = await _context.permisoEspecifico.AsNoTracking()
                    .Where(pe => pe.idRol == idRol && pe.habilitado == true && pe.idPermisoTipoNavigation != null)
                    .Select(pe => new { pe.idPermisoTipoNavigation!.idSubModulo, pe.idPermisoTipoNavigation.clave })
                    .ToListAsync(ct);

                resultado = new PermisosUsuario(
                    porSubModulo
                        .GroupBy(p => p.idSubModulo)
                        .ToDictionary(g => g.Key, g => new PermisoSubModulo(
                            g.Any(p => p.canRead == true),
                            g.Any(p => p.canAdd == true),
                            g.Any(p => p.canEdit == true),
                            g.Any(p => p.canDelete == true))),
                    especificos
                        .Where(e => e.idSubModulo != null && e.clave != null)
                        .Select(e => (e.idSubModulo!.Value, e.clave!))
                        .ToHashSet());
            }

            _cache.Set(claveCache, resultado, DuracionCache);
            return resultado;
        }

        private sealed record PermisoSubModulo(bool canRead, bool canAdd, bool canEdit, bool canDelete);

        private sealed record PermisosUsuario(
            Dictionary<int, PermisoSubModulo> PorSubModulo,
            HashSet<(int idSubModulo, string clave)> Especificos)
        {
            public static readonly PermisosUsuario Vacio = new(new(), new());
        }
    }
}
