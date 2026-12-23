using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Logistica.Vehiculo;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public class VehiculoService : IVehiculoService
    {
        private readonly base_nuevaContext _context;
        private readonly IMapper _mapper;

        public VehiculoService(base_nuevaContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public Task<List<VehiculoDto>> ListarAsync(CancellationToken ct) =>
            _context.vehiculo.AsNoTracking()
                .OrderByDescending(v => v.activo).ThenBy(v => v.codigo)
                .ProjectTo<VehiculoDto>(_mapper.ConfigurationProvider)
                .ToListAsync(ct);

        public Task<VehiculoDto?> ObtenerAsync(int idVehiculo, CancellationToken ct) =>
            _context.vehiculo.AsNoTracking()
                .Where(v => v.idVehiculo == idVehiculo)
                .ProjectTo<VehiculoDto>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync(ct);

        public async Task<int> CrearAsync(AddVehiculoDto dto, string usuario, CancellationToken ct)
        {
            var codigo = dto.codigo!.Trim();
            var placa = dto.placa!.Trim();
            await ExigirCodigoYPlacaLibresAsync(codigo, placa, null, ct);

            var entidad = new vehiculo
            {
                codigo = codigo,
                placa = placa,
                tipo = Limpio(dto.tipo),
                capacidadKg = dto.capacidadKg,
                capacidadTanqueGal = dto.capacidadTanqueGal,
                restringido = dto.restringido,
                activo = true,
                registradoPor = usuario,
                fechaRegistro = DateTime.Now
            };
            _context.vehiculo.Add(entidad);
            await _context.SaveChangesAsync(ct);
            return entidad.idVehiculo;
        }

        public async Task ActualizarAsync(int idVehiculo, UpdateVehiculoDto dto, string usuario, CancellationToken ct)
        {
            var entidad = await _context.vehiculo.FirstOrDefaultAsync(v => v.idVehiculo == idVehiculo, ct)
                ?? throw new LogisticaNoEncontradoException("El vehículo no existe.");

            var codigo = dto.codigo!.Trim();
            var placa = dto.placa!.Trim();
            await ExigirCodigoYPlacaLibresAsync(codigo, placa, idVehiculo, ct);

            entidad.codigo = codigo;
            entidad.placa = placa;
            entidad.tipo = Limpio(dto.tipo);
            entidad.capacidadKg = dto.capacidadKg;
            entidad.capacidadTanqueGal = dto.capacidadTanqueGal;
            entidad.restringido = dto.restringido;
            entidad.activo = dto.activo ?? entidad.activo;
            entidad.actualizadoPor = usuario;
            entidad.fechaActualizacion = DateTime.Now;

            await _context.SaveChangesAsync(ct);
        }

        private async Task ExigirCodigoYPlacaLibresAsync(string codigo, string placa, int? idActual, CancellationToken ct)
        {
            var repetido = await _context.vehiculo.AnyAsync(v =>
                (idActual == null || v.idVehiculo != idActual) && (v.codigo == codigo || v.placa == placa), ct);
            if (repetido)
                throw new LogisticaConflictoException("Ya existe un vehículo con ese código o placa.");
        }

        private static string? Limpio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
    }
}
