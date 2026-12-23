using Sistema_Produccion_3_Backend.DTO.Logistica.Vehiculo;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public interface IVehiculoService
    {
        Task<List<VehiculoDto>> ListarAsync(CancellationToken ct);
        Task<VehiculoDto?> ObtenerAsync(int idVehiculo, CancellationToken ct);
        Task<int> CrearAsync(AddVehiculoDto dto, string usuario, CancellationToken ct);
        Task ActualizarAsync(int idVehiculo, UpdateVehiculoDto dto, string usuario, CancellationToken ct);
    }
}
