using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public interface IGiraRutaService
    {
        /// <summary>Lista con filtros, fecha más reciente primero. Sin archivadas.</summary>
        Task<List<GiraRutaListaDto>> ListarAsync(FiltroGirasDto filtro, CancellationToken ct);

        /// <summary>Detalle. La bitácora solo se llena si el usuario tiene ver_logs. null si no existe.</summary>
        Task<GiraRutaDto?> ObtenerAsync(int idGira, string usuario, CancellationToken ct);

        /// <summary>Detalle sin bitácora, para otras vistas de la gira (app del motorista).</summary>
        Task<T?> CargarDetalleAsync<T>(int idGira, CancellationToken ct) where T : GiraRutaDto, new();

        /// <summary>Eventos de la gira, del más antiguo al más reciente.</summary>
        Task<List<BitacoraGiraDto>> ListarBitacoraAsync(int idGira, CancellationToken ct);

        /// <summary>Crea la gira en Borrador con sus paradas y sus eventos, en una transacción.</summary>
        Task<int> CrearAsync(AddGiraRutaDto dto, string usuario, CancellationToken ct);

        /// <summary>Edita una gira en Borrador o Asignada. Si está Asignada, vuelve a validar los bloqueos.</summary>
        Task ActualizarAsync(int idGira, UpdateGiraRutaDto dto, string usuario, CancellationToken ct);

        /// <summary>Deja la gira con esas gestiones y en ese orden. Si está Asignada, vuelve a validar los bloqueos.</summary>
        Task ActualizarParadasAsync(int idGira, List<int> idsGestion, string usuario, CancellationToken ct);

        /// <summary>Borrador → Asignada. Devuelve los avisos que no impiden confirmar.</summary>
        Task<List<string>> ConfirmarAsync(int idGira, string usuario, CancellationToken ct);

        /// <summary>Borrador o Asignada → Cancelada. Sus gestiones vuelven a Pendiente.</summary>
        Task CancelarAsync(int idGira, CancelarGiraDto dto, string usuario, CancellationToken ct);
    }
}
