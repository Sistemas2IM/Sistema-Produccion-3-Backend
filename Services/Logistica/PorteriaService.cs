using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Models;
using Sistema_Produccion_3_Backend.Services.Anexos;
using Sistema_Produccion_3_Backend.Validators.Logistica;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public interface IPorteriaService
    {
        /// <summary>Giras confirmadas de hoy, por hora de salida.</summary>
        Task<List<GiraPorteriaListaDto>> ListarHoyAsync(CancellationToken ct);

        /// <summary>Datos para la revisión. null si no existe. El QR, el número y la lista llegan aquí con el idGira.</summary>
        Task<GiraPorteriaDto?> ObtenerAsync(int idGira, CancellationToken ct);

        /// <summary>
        /// Asignada → En ruta. Guarda salida, checklist, incidencias, anexos y bitácora en una transacción.
        /// Las fallas y los faltantes no impiden la salida. fotos: idItem → foto de la falla.
        /// </summary>
        Task<AutorizarSalidaResponseDTO> AutorizarAsync(int idGira, AutorizarSalidaDto dto, IFormFile firma,
            IReadOnlyDictionary<int, IFormFile> fotos, string usuario, CancellationToken ct);
    }

    public class PorteriaService : IPorteriaService
    {
        private readonly base_nuevaContext _context;
        private readonly IAnexoService _anexos;

        public PorteriaService(base_nuevaContext context, IAnexoService anexos)
        {
            _context = context;
            _anexos = anexos;
        }

        // ---------------------------------------------------------------- Lectura

        public async Task<List<GiraPorteriaListaDto>> ListarHoyAsync(CancellationToken ct)
        {
            var hoy = DateOnly.FromDateTime(DateTime.Now);
            var giras = await _context.giraRuta.AsNoTracking()
                .Where(g => g.fechaGira == hoy && !g.archivado
                            && g.idEstado != EstadoGira.Borrador && g.idEstado != EstadoGira.Cancelada)
                .OrderBy(g => g.horaSalida).ThenBy(g => g.idGira)
                .Select(Proyeccion<GiraPorteriaListaDto>())
                .ToListAsync(ct);
            giras.ForEach(CalcularAtraso);
            return giras;
        }

        public async Task<GiraPorteriaDto?> ObtenerAsync(int idGira, CancellationToken ct)
        {
            var q = _context.giraRuta.AsNoTracking().Where(g => g.idGira == idGira);
            var dto = await q.Select(Proyeccion<GiraPorteriaDto>()).FirstOrDefaultAsync(ct);
            if (dto is null) return null;
            CalcularAtraso(dto);

            var extra = await q.Select(g => new { g.kmInicial, g.observacionDocumentos }).FirstAsync(ct);
            dto.kmInicial = extra.kmInicial;
            dto.observacionDocumentos = extra.observacionDocumentos;

            dto.documentos = await _context.giraGestion.AsNoTracking()
                .Where(p => p.idGira == idGira
                            && (p.idGestionNavigation.tipoDocumento != null || p.idGestionNavigation.numeroDocumento != null))
                .OrderBy(p => p.orden)
                .Select(p => new DocumentoPorteriaDto
                {
                    idGiraGestion = p.idGiraGestion,
                    codigoGestion = p.idGestionNavigation.idTipoGestionNavigation.prefijo + p.idGestion.ToString(),
                    tipoDocumento = p.idGestionNavigation.tipoDocumento,
                    numeroDocumento = p.idGestionNavigation.numeroDocumento,
                    documentoFaltante = p.documentoFaltante
                })
                .ToListAsync(ct);

            dto.revisiones = await _context.revisionVehiculoGira.AsNoTracking()
                .Where(r => r.idGira == idGira)
                .OrderBy(r => r.idItemNavigation.orden).ThenBy(r => r.idRevision)
                .Select(r => new RevisionVehiculoDto
                {
                    idRevision = r.idRevision,
                    idGira = r.idGira,
                    idItem = r.idItem,
                    nombreItem = r.idItemNavigation.nombre,
                    correcto = r.correcto,
                    observacion = r.observacion
                })
                .ToListAsync(ct);
            return dto;
        }

        private static Expression<Func<giraRuta, T>> Proyeccion<T>() where T : GiraPorteriaListaDto, new() =>
            g => new T
            {
                idGira = g.idGira,
                fechaGira = g.fechaGira,
                horaSalida = HoraLogistica.Formato(g.horaSalida),
                motorista = g.motorista,
                nombreMotorista = ((g.motoristaNavigation.nombres ?? "") + " " + (g.motoristaNavigation.apellidos ?? "")).Trim(),
                codigoVehiculo = g.idVehiculoNavigation.codigo,
                placa = g.idVehiculoNavigation.placa,
                idEstado = g.idEstado,
                nombreEstado = g.idEstadoNavigation.nombreEstado,
                cantidadGestiones = g.giraGestion.Count,
                tieneArranque = g.fechaArranque != null,
                fechaSalidaReal = g.fechaSalidaReal,
                cantidadFaltantes = g.giraGestion.Count(p => p.documentoFaltante),
                cantidadFallas = g.revisionVehiculoGira.Count(r => !r.correcto)
            };

        private static void CalcularAtraso(GiraPorteriaListaDto g)
        {
            if (g.fechaSalidaReal is DateTime real && HoraLogistica.TryParse(g.horaSalida, out var programada))
                g.minutosAtraso = Atraso(g.fechaGira, programada, real);
        }

        private static int Atraso(DateOnly fecha, TimeOnly programada, DateTime real) =>
            Math.Max(0, (int)(real - fecha.ToDateTime(programada)).TotalMinutes);

        // ---------------------------------------------------------------- Autorización

        public async Task<AutorizarSalidaResponseDTO> AutorizarAsync(int idGira, AutorizarSalidaDto dto, IFormFile firma,
            IReadOnlyDictionary<int, IFormFile> fotos, string usuario, CancellationToken ct)
        {
            var checklist = dto.checklist!;
            var fallas = checklist.Where(p => p.correcto == false).ToList();

            // Los archivos se revisan antes de abrir la transacción.
            _anexos.Validar(TipoEntidadAnexo.GiraRuta, firma);
            foreach (var falla in fallas)
            {
                if (!fotos.TryGetValue(falla.idItem, out var foto))
                    throw new AnexoInvalidoException($"Falta la foto de la falla (foto_{falla.idItem}).");
                _anexos.Validar(TipoEntidadAnexo.IncidenciaGira, foto);
            }

            try
            {
                await using var tx = await _context.Database.BeginTransactionAsync(ct);
                var gira = await _context.BloquearGiraAsync(idGira, ct);

                if (await RespuestaPreviaAsync(gira, dto.uuidDispositivo!.Value, ct) is { } previa) return previa;
                ExigirLista(gira);

                var items = await NombresDelChecklistAsync(checklist, ct);
                var sinDocumento = dto.idsParadaSinDocumento ?? new List<int>();
                await MarcarFaltantesAsync(idGira, sinDocumento, usuario, ct);

                var ahora = DateTime.Now;
                gira.idEstado = EstadoGira.EnRuta;
                gira.fechaSalidaReal = ahora;
                gira.salidaAutorizadaPor = usuario;
                gira.observacionDocumentos = Limpio(dto.observacionDocumentos);
                gira.actualizadoPor = usuario;
                gira.fechaActualizacion = ahora;

                foreach (var p in checklist)
                    _context.revisionVehiculoGira.Add(new revisionVehiculoGira
                    {
                        idGira = idGira,
                        idItem = p.idItem,
                        correcto = p.correcto == true,
                        observacion = Limpio(p.observacion)
                    });

                var incidencias = fallas.Select(f => new incidenciaGira
                {
                    idGira = idGira,
                    idTipoIncidencia = TipoIncidencia.FallaVehiculo,
                    descripcion = $"{items[f.idItem]}: {f.observacion!.Trim()}",
                    idEstado = EstadoIncidencia.Abierta,
                    tipoReporte = TipoReporteLogistica.Incidencia,
                    registradoPor = usuario,
                    fechaRegistro = ahora
                }).ToList();
                _context.incidenciaGira.AddRange(incidencias);
                await _context.SaveChangesAsync(ct); // da los idIncidencia que usan los anexos y la bitácora

                var atraso = Atraso(gira.fechaGira, gira.horaSalida, ahora);
                _context.bitacoraGira.Add(new bitacoraGira
                {
                    idGira = idGira,
                    idTipoEvento = EventoBitacoraLogistica.SalidaAutorizada,
                    comentario = Resumen(fallas.Count, sinDocumento.Count, atraso),
                    estadoAnterior = EstadoGira.Asignada,
                    estadoNuevo = EstadoGira.EnRuta,
                    uuidDispositivo = dto.uuidDispositivo,
                    usuario = usuario,
                    fecha = ahora
                });

                await _anexos.GuardarAsync(TipoEntidadAnexo.GiraRuta, idGira, firma, usuario, "Firma del vigilante", ct);
                for (var i = 0; i < fallas.Count; i++)
                {
                    var incidencia = incidencias[i];
                    _context.bitacoraGira.Add(new bitacoraGira
                    {
                        idGira = idGira,
                        idIncidencia = incidencia.idIncidencia,
                        idTipoEvento = EventoBitacoraLogistica.IncidenciaRegistrada,
                        comentario = incidencia.descripcion,
                        usuario = usuario,
                        fecha = ahora
                    });
                    await _anexos.GuardarAsync(TipoEntidadAnexo.IncidenciaGira, incidencia.idIncidencia,
                        fotos[fallas[i].idItem], usuario, $"Falla: {items[fallas[i].idItem]}", ct);
                }

                await _context.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                return new AutorizarSalidaResponseDTO
                {
                    message = "Salida autorizada.",
                    fechaSalidaReal = ahora,
                    minutosAtraso = atraso,
                    idsIncidencia = incidencias.Select(i => i.idIncidencia).ToList()
                };
            }
            catch
            {
                _anexos.DescartarArchivos(); // la transacción se revirtió: no dejar archivos sin fila
                throw;
            }
        }

        /// <summary>El teléfono reintentó una autorización que sí se guardó: se devuelve el mismo resultado.</summary>
        private async Task<AutorizarSalidaResponseDTO?> RespuestaPreviaAsync(giraRuta gira, Guid uuid, CancellationToken ct)
        {
            var evento = await _context.bitacoraGira.AsNoTracking()
                .Where(b => b.uuidDispositivo == uuid)
                .Select(b => new { b.idGira, b.idTipoEvento, b.fecha })
                .FirstOrDefaultAsync(ct);
            if (evento is null) return null;
            if (evento.idGira != gira.idGira || evento.idTipoEvento != EventoBitacoraLogistica.SalidaAutorizada)
                throw new LogisticaConflictoException("Ese identificador ya se usó en otro registro.");

            var salida = gira.fechaSalidaReal ?? evento.fecha;
            return new AutorizarSalidaResponseDTO
            {
                message = "Salida autorizada.",
                fechaSalidaReal = salida,
                minutosAtraso = Atraso(gira.fechaGira, gira.horaSalida, salida),
                // Las de portería se registran a la misma hora que la salida.
                idsIncidencia = await _context.incidenciaGira
                    .Where(i => i.idGira == gira.idGira && i.idTipoIncidencia == TipoIncidencia.FallaVehiculo
                                && i.fechaRegistro == gira.fechaSalidaReal)
                    .OrderBy(i => i.idIncidencia).Select(i => i.idIncidencia).ToListAsync(ct)
            };
        }

        private static void ExigirLista(giraRuta gira)
        {
            if (gira.fechaSalidaReal.HasValue) throw new LogisticaConflictoException($"La gira {gira.idGira} ya salió.");
            if (gira.idEstado == EstadoGira.Cancelada) throw new LogisticaConflictoException($"La gira {gira.idGira} está cancelada.");
            if (gira.idEstado != EstadoGira.Asignada) throw new LogisticaConflictoException($"La gira {gira.idGira} aún no está confirmada.");
            if (gira.fechaGira != DateOnly.FromDateTime(DateTime.Now))
                throw new LogisticaConflictoException($"La gira {gira.idGira} está programada para el {ReglasGira.Fecha(gira.fechaGira)}, no para hoy.");
            // Cambiar gestiones o vehículo después de confirmar obliga a revisar de nuevo (GiraRutaService).
            if (gira.fechaCarga is null)
                throw new LogisticaConflictoException($"La carga de la gira {gira.idGira} está sin confirmar.");
            if (gira.fechaArranque is null)
                throw new LogisticaConflictoException($"La gira {gira.idGira} aún no tiene arranque registrado.");
        }

        /// <summary>Exige todos los puntos activos. Acepta uno desactivado hace poco: la app pudo cargarlo antes.</summary>
        private async Task<Dictionary<int, string>> NombresDelChecklistAsync(List<PuntoChecklistDto> checklist, CancellationToken ct)
        {
            var items = await _context.checklistVehiculo.AsNoTracking().ToDictionaryAsync(i => i.idItem, ct);
            var enviados = checklist.Select(p => p.idItem).ToHashSet();
            if (enviados.Any(id => !items.ContainsKey(id)))
                throw new LogisticaReglaException("El checklist tiene un punto que no existe.");
            var faltan = items.Values.Where(i => i.activo && !enviados.Contains(i.idItem)).Select(i => i.nombre).ToList();
            if (faltan.Count > 0)
                throw new LogisticaReglaException($"Falta revisar: {string.Join(", ", faltan)}.");
            return items.ToDictionary(i => i.Key, i => i.Value.nombre);
        }

        private async Task MarcarFaltantesAsync(int idGira, List<int> ids, string usuario, CancellationToken ct)
        {
            if (ids.Count == 0) return;
            var paradas = await _context.giraGestion.Where(p => p.idGira == idGira && ids.Contains(p.idGiraGestion)).ToListAsync(ct);
            if (paradas.Count != ids.Count)
                throw new LogisticaReglaException("Alguno de los documentos faltantes no es de esta gira.");
            foreach (var p in paradas)
            {
                p.documentoFaltante = true;
                p.actualizadoPor = usuario;
                p.fechaActualizacion = DateTime.Now;
            }
        }

        private static string Resumen(int fallas, int faltantes, int atraso)
        {
            var partes = new List<string>
            {
                fallas == 0 ? "Checklist sin fallas" : fallas == 1 ? "1 falla en el checklist" : $"{fallas} fallas en el checklist"
            };
            if (faltantes > 0) partes.Add(faltantes == 1 ? "1 documento faltante" : $"{faltantes} documentos faltantes");
            partes.Add(atraso > 0 ? $"{atraso} min de atraso" : "a tiempo");
            return string.Join("; ", partes);
        }

        private static string? Limpio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
    }
}
