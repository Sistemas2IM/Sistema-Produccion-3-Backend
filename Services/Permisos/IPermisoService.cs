namespace Sistema_Produccion_3_Backend.Services.Permisos
{
    public enum AccionPermiso { Leer, Agregar, Editar, Eliminar }

    /// <summary>
    /// Permisos del usuario según su rol: permiso (por submódulo) y permisoEspecifico (por clave).
    /// El token no lleva rol ni permisos, así que se consultan en la base y se guardan unos minutos en caché.
    /// </summary>
    public interface IPermisoService
    {
        Task<bool> TieneAccesoAsync(string user, int idSubModulo, AccionPermiso accion, CancellationToken ct = default);
        Task<bool> TienePermisoEspecificoAsync(string user, int idSubModulo, string clave, CancellationToken ct = default);
    }
}
