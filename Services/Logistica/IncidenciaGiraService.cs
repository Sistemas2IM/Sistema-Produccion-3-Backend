using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Models;
using Sistema_Produccion_3_Backend.Services.Permisos;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    /// <summary>
    /// Seguimiento de incidencias en el escritorio. Abierta → En seguimiento → Cerrada, solo hacia adelante
    /// (se puede cerrar directo). No depende del estado de la gira ni lo cambia. El alta la hacen la app y portería.
    /// </summary>
    public interface IIncidenciaGiraService
    {
        Task<List<IncidenciaGiraListaDto>> ListarAsync(FiltroIncidenciasDto filtro, CancellationToken ct);
        /// <summary>null si no existe.</summary>
        Task<IncidenciaGiraDto?> ObtenerAsync(int idIncidencia, string usuario, CancellationToken ct);
        /// <summary>Cambia el estado o, si es el mismo, solo agrega el comentario.</summary>
        Task CambiarEstadoAsync(int idIncidencia, CambioEstadoIncidenciaDto dto, string usuario, CancellationToken ct);
    }

    public class IncidenciaGiraService : IIncidenciaGiraService
    {
        private readonly base_nuevaContext _context;
        private readonly IPermisoService _permisos;

        public IncidenciaGiraService(base_nuevaContext context, IPermisoService permisos)
        {
            _context = context;
            _permisos = permisos;
        }

        public Task<List<IncidenciaGiraListaDto>> ListarAsync(FiltroIncidenciasDto filtro, CancellationToken ct)
        {
            var q = Vigentes();
            if (filtro.idEstado.HasValue) q = q.Where(i => i.idEstado == filtro.idEstado);
            if (filtro.idTipoIncidencia.HasValue) q = q.Where(i => i.idTipoIncidencia == filtro.idTipoIncidencia);
            if (filtro.idGira.HasValue) q = q.Where(i => i.idGira == filtro.idGira);
            if (filtro.desde.HasValue)
            {
                var desde = filtro.desde.Value.ToDateTime(TimeOnly.MinValue);
                q = q.Where(i => i.fechaRegistro >= desde);
            }
            if (filtro.hasta.HasValue)
            {
                var siguiente = filtro.hasta.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
                q = q.Where(i => i.fechaRegistro < siguiente);
            }
            return Proyectar<IncidenciaGiraListaDto>(q.OrderByDescending(i => i.fechaRegistro).ThenByDescending(i => i.idIncidencia))
                .ToListAsync(ct);
        }

        public async Task<IncidenciaGiraDto?> ObtenerAsync(int idIncidencia, string usuario, CancellationToken ct)
        {
            var dto = await Proyectar<IncidenciaGiraDto>(Vigentes().Where(i => i.idIncidencia == idIncidencia)).FirstOrDefaultAsync(ct);
            if (dto is not null &&
                await _permisos.TienePermisoEspecificoAsync(usuario, SubModuloLogistica.Incidencias, PermisoLogistica.VerLogs, ct))
                dto.bitacora = await _context.bitacoraGira.Where(b => b.idIncidencia == idIncidencia).ListarEventosAsync(ct);
            return dto;
        }

        public async Task CambiarEstadoAsync(int idIncidencia, CambioEstadoIncidenciaDto dto, string usuario, CancellationToken ct)
        {
            var nuevo = dto.idEstadoNuevo!.Value;
            var estados = await _context.estadosReporte.AsNoTracking()
                .Where(e => e.tipoReporte == TipoReporteLogistica.Incidencia)
                .ToDictionaryAsync(e => e.idEstadoReporte, e => e.nombreEstado, ct);
            if (!estados.ContainsKey(nuevo)) throw new LogisticaReglaException("El estado de la incidencia no es válido.");

            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            // Bloqueada hasta el final: dos cambios a la misma incidencia van uno tras otro.
            var incidencia = (await _context.incidenciaGira
                    .FromSqlInterpolated($"SELECT * FROM dbo.incidenciaGira WITH (UPDLOCK, ROWLOCK) WHERE idIncidencia = {idIncidencia}")
                    .ToListAsync(ct))
                .FirstOrDefault(i => !i.cancelado && !i.archivado)
                ?? throw new LogisticaNoEncontradoException("La incidencia no existe.");

            var anterior = incidencia.idEstado;
            if (anterior == EstadoIncidencia.Cerrada) throw new LogisticaConflictoException("La incidencia ya está cerrada.");
            // Los ids siguen el orden del flujo: 72 Abierta, 73 En seguimiento, 74 Cerrada.
            if (nuevo < anterior) throw new LogisticaConflictoException($"La incidencia ya está {estados[anterior]}; no puede volver atrás.");

            var cambia = nuevo != anterior;
            var comentario = dto.comentario!.Trim();
            var ahora = DateTime.Now;
            incidencia.idEstado = nuevo;
            incidencia.actualizadoPor = usuario;
            incidencia.fechaActualizacion = ahora;
            _context.bitacoraGira.Add(new bitacoraGira
            {
                idGira = incidencia.idGira,
                idGiraGestion = incidencia.idGiraGestion,
                idIncidencia = idIncidencia,
                idTipoEvento = !cambia ? EventoBitacoraLogistica.Comentario
                    : nuevo == EstadoIncidencia.Cerrada ? EventoBitacoraLogistica.Cierre
                    : EventoBitacoraLogistica.CambioEstado,
                comentario = cambia ? $"{estados[anterior]} → {estados[nuevo]}: {comentario}" : comentario,
                estadoAnterior = cambia ? anterior : null,
                estadoNuevo = cambia ? nuevo : null,
                usuario = usuario,
                fecha = ahora
            });
            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }

        private IQueryable<incidenciaGira> Vigentes() =>
            _context.incidenciaGira.AsNoTracking().Where(i => !i.cancelado && !i.archivado);

        private static IQueryable<T> Proyectar<T>(IQueryable<incidenciaGira> q) where T : IncidenciaGiraListaDto, new() =>
            q.Select(i => new T
            {
                idIncidencia = i.idIncidencia,
                codigo = "INC-" + i.idIncidencia,
                idGira = i.idGira,
                codigoGira = i.idGira.ToString(),
                idGiraGestion = i.idGiraGestion,
                codigoGestion = i.idGiraGestion == null ? null
                    : i.idGiraGestionNavigation.idGestionNavigation.idTipoGestionNavigation.prefijo + i.idGiraGestionNavigation.idGestion,
                idTipoIncidencia = i.idTipoIncidencia,
                nombreTipoIncidencia = i.idTipoIncidenciaNavigation.nombre,
                descripcion = i.descripcion,
                idEstado = i.idEstado,
                nombreEstado = i.idEstadoNavigation.nombreEstado,
                motorista = i.idGiraNavigation.motorista,
                nombreMotorista = ((i.idGiraNavigation.motoristaNavigation.nombres ?? "") + " "
                    + (i.idGiraNavigation.motoristaNavigation.apellidos ?? "")).Trim(),
                codigoVehiculo = i.idGiraNavigation.idVehiculoNavigation.codigo,
                registradoPor = i.registradoPor,
                nombreRegistradoPor = ((i.registradoPorNavigation.nombres ?? "") + " " + (i.registradoPorNavigation.apellidos ?? "")).Trim(),
                fechaRegistro = i.fechaRegistro,
                actualizadoPor = i.actualizadoPor,
                fechaActualizacion = i.fechaActualizacion
            });
    }
}
