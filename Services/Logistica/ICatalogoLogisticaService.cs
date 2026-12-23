using Sistema_Produccion_3_Backend.DTO.Logistica.Catalogo;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public interface ICatalogoLogisticaService
    {
        /// <summary>Todos los catálogos. Sin inactivos por defecto (móvil y formularios).</summary>
        Task<CatalogosLogisticaDto> ObtenerAsync(bool incluirInactivos, CancellationToken ct);

        /// <summary>Una sola lista (mismo DTO que su propiedad en CatalogosLogisticaDto). Catálogo desconocido: 404.</summary>
        Task<object> ObtenerCatalogoAsync(string catalogo, bool incluirInactivos, CancellationToken ct);

        /// <summary>Alta en conceptosGasto, tiposIncidencia, motivosNoRealizada, checklist o subtipos. Devuelve el id.</summary>
        Task<int> CrearItemAsync(string catalogo, AddCatalogoItemDto dto, CancellationToken ct);

        Task ActualizarItemAsync(string catalogo, int id, UpdateCatalogoItemDto dto, CancellationToken ct);

        /// <summary>Reemplaza todas las franjas de restricción en una transacción.</summary>
        Task ReemplazarRestriccionAsync(List<RestriccionFranjaDto> franjas, CancellationToken ct);

        /// <summary>Actualiza parámetros existentes; una clave que no existe responde 404.</summary>
        Task ActualizarParametrosAsync(List<ParametroValorDto> parametros, string usuario, CancellationToken ct);
    }
}
