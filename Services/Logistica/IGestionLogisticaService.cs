using Sistema_Produccion_3_Backend.DTO.Logistica.Gestion;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public interface IGestionLogisticaService
    {
        /// <summary>Lista con filtros, más reciente primero. Sin archivadas.</summary>
        Task<List<GestionLogisticaListaDto>> ListarAsync(FiltroGestionesDto filtro, CancellationToken ct);

        /// <summary>
        /// Gestiones para armar giras: Pendiente, modalidad Gira, sin cancelar ni archivar. Con lectura de Giras de ruta
        /// vienen todas; solo con lectura de Traslados, únicamente los traslados.
        /// </summary>
        Task<List<GestionLogisticaListaDto>> ListarPendientesAsync(string usuario, CancellationToken ct);

        /// <summary>Gestiones de una gira, en el orden de visita.</summary>
        Task<List<GestionLogisticaListaDto>> ListarDeGiraAsync(int idGira, CancellationToken ct);

        /// <summary>Detalle con horario, entregas de PT e intentos anteriores. null si no existe.</summary>
        Task<GestionLogisticaDto?> ObtenerAsync(int idGestion, CancellationToken ct);

        /// <summary>Crea la gestión, su horario, sus entregas de PT y el evento de creación en una transacción.</summary>
        Task<(int idGestion, string codigo, string mensaje)> CrearAsync(AddGestionLogisticaDto dto, string usuario, CancellationToken ct);

        /// <summary>Edita la gestión y reemplaza su horario (y sus entregas de PT si vienen).</summary>
        Task ActualizarAsync(int idGestion, UpdateGestionLogisticaDto dto, string usuario, CancellationToken ct);

        /// <summary>Pendiente → Cancelada, con su evento de bitácora (comentario = motivo).</summary>
        Task CancelarAsync(int idGestion, CancelarGestionDto dto, string usuario, CancellationToken ct);

        /// <summary>No realizada → Pendiente, para asignarla a otra gira. Cambia la fecha de compromiso si viene.</summary>
        Task ReintentarAsync(int idGestion, ReintentarGestionDto dto, string usuario, CancellationToken ct);
    }
}
