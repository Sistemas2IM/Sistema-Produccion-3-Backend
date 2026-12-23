using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Models;
using Sistema_Produccion_3_Backend.Validators.Logistica;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public interface IGiraMotoristaService
    {
        /// <summary>En ruta; si no, la Asignada de hoy que sale primero; si no, la Asignada atrasada más reciente. null si no hay.</summary>
        Task<GiraMotoristaDto?> ObtenerActualAsync(string motorista, CancellationToken ct);

        /// <summary>La gira con el formato de la app. No comprueba de quién es.</summary>
        Task<GiraMotoristaDto> DetalleAsync(int idGira, CancellationToken ct);

        /// <summary>Las demás giras Asignadas, de la más cercana a la más lejana.</summary>
        Task<List<GiraMotoristaListaDto>> ListarProximasAsync(string motorista, CancellationToken ct);

        /// <summary>Giras que ya regresaron, de la más reciente a la más antigua.</summary>
        Task<List<GiraMotoristaListaDto>> ListarAnterioresAsync(string motorista, CancellationToken ct);
    }

    /// <summary>Consultas de la app para el motorista.</summary>
    public class GiraMotoristaService : IGiraMotoristaService
    {
        private readonly base_nuevaContext _context;
        private readonly IGiraRutaService _giras;

        public GiraMotoristaService(base_nuevaContext context, IGiraRutaService giras)
        {
            _context = context;
            _giras = giras;
        }

        public async Task<GiraMotoristaDto?> ObtenerActualAsync(string motorista, CancellationToken ct)
        {
            return await IdActualAsync(motorista, ct) is int idGira ? await DetalleAsync(idGira, ct) : null;
        }

        public async Task<GiraMotoristaDto> DetalleAsync(int idGira, CancellationToken ct)
        {
            var dto = await _giras.CargarDetalleAsync<GiraMotoristaDto>(idGira, ct)
                ?? throw new LogisticaNoEncontradoException("La gira no existe.");

            var vehiculo = await _context.vehiculo.AsNoTracking()
                .Where(v => v.idVehiculo == dto.idVehiculo)
                .Select(v => new { v.placa, v.capacidadTanqueGal })
                .FirstAsync(ct);
            dto.placa = vehiculo.placa;
            dto.capacidadTanqueGal = vehiculo.capacidadTanqueGal;
            dto.ultimoKm = await _context.UltimoKmAsync(dto.idVehiculo, idGira, ct);

            dto.incidencias = await _context.incidenciaGira.AsNoTracking()
                .Where(i => i.idGira == idGira && !i.cancelado)
                .OrderBy(i => i.idIncidencia)
                .Select(i => new IncidenciaGiraResumenDto
                {
                    idIncidencia = i.idIncidencia,
                    idGiraGestion = i.idGiraGestion,
                    idTipoIncidencia = i.idTipoIncidencia,
                    nombreTipoIncidencia = i.idTipoIncidenciaNavigation.nombre,
                    descripcion = i.descripcion,
                    idEstado = i.idEstado,
                    fechaRegistro = i.fechaRegistro
                })
                .ToListAsync(ct);
            return dto;
        }

        public async Task<List<GiraMotoristaListaDto>> ListarProximasAsync(string motorista, CancellationToken ct)
        {
            var actual = await IdActualAsync(motorista, ct);
            return await DelMotorista(motorista)
                .Where(g => g.idEstado == EstadoGira.Asignada && g.idGira != actual)
                .OrderBy(g => g.fechaGira).ThenBy(g => g.horaSalida).ThenBy(g => g.idGira)
                .Select(Proyeccion)
                .ToListAsync(ct);
        }

        public Task<List<GiraMotoristaListaDto>> ListarAnterioresAsync(string motorista, CancellationToken ct) =>
            DelMotorista(motorista)
                .Where(g => g.idEstado == EstadoGira.PendienteLiquidacion || g.idEstado == EstadoGira.EnRevision
                            || g.idEstado == EstadoGira.Cerrada)
                .OrderByDescending(g => g.fechaGira).ThenByDescending(g => g.idGira)
                .Select(Proyeccion)
                .ToListAsync(ct);

        private IQueryable<giraRuta> DelMotorista(string motorista) =>
            _context.giraRuta.AsNoTracking().Where(g => g.motorista == motorista && !g.cancelado && !g.archivado);

        private async Task<int?> IdActualAsync(string motorista, CancellationToken ct)
        {
            var hoy = DateOnly.FromDateTime(DateTime.Now);
            var candidatas = await DelMotorista(motorista)
                .Where(g => g.idEstado == EstadoGira.EnRuta || (g.idEstado == EstadoGira.Asignada && g.fechaGira <= hoy))
                .Select(g => new { g.idGira, g.idEstado, g.fechaGira, g.horaSalida })
                .ToListAsync(ct);

            return candidatas
                .OrderBy(g => g.idEstado == EstadoGira.EnRuta ? 0 : 1)
                .ThenByDescending(g => g.fechaGira) // hoy va antes que las atrasadas
                .ThenBy(g => g.horaSalida).ThenBy(g => g.idGira)
                .Select(g => (int?)g.idGira)
                .FirstOrDefault();
        }

        private static readonly Expression<Func<giraRuta, GiraMotoristaListaDto>> Proyeccion = g => new GiraMotoristaListaDto
        {
            idGira = g.idGira,
            fechaGira = g.fechaGira,
            horaSalida = HoraLogistica.Formato(g.horaSalida),
            zona = g.zona,
            codigoVehiculo = g.idVehiculoNavigation.codigo,
            placa = g.idVehiculoNavigation.placa,
            idEstado = g.idEstado,
            nombreEstado = g.idEstadoNavigation.nombreEstado,
            cantidadGestiones = g.giraGestion.Count,
            totalEntregado = g.giraGestion
                .Where(p => p.idEstado == EstadoParada.Realizada && !p.entregaParcial && p.idGestionNavigation.idTipoGestion == TipoGestion.Entrega)
                .Sum(p => p.idGestionNavigation.montoDocumento) ?? 0m
        };
    }
}
