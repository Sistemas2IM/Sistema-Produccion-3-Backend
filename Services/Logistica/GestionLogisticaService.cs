using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gestion;
using Sistema_Produccion_3_Backend.Models;
using Sistema_Produccion_3_Backend.Services.Permisos;
using Sistema_Produccion_3_Backend.Validators.Logistica;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public class GestionLogisticaService : IGestionLogisticaService
    {
        // Estados de gira en los que la gestión ya salió: no se edita.
        private static readonly int[] EstadosGiraEnCurso =
            { EstadoGira.EnRuta, EstadoGira.PendienteLiquidacion, EstadoGira.EnRevision, EstadoGira.Cerrada };

        private readonly base_nuevaContext _context;
        private readonly IPermisoService _permisos;

        public GestionLogisticaService(base_nuevaContext context, IPermisoService permisos)
        {
            _context = context;
            _permisos = permisos;
        }

        // ---------------------------------------------------------------- Lectura

        public async Task<List<GestionLogisticaListaDto>> ListarAsync(FiltroGestionesDto filtro, CancellationToken ct)
        {
            var q = _context.gestionLogistica.AsNoTracking().Where(g => !g.archivado);

            if (filtro.idEstado.HasValue) q = q.Where(g => g.idEstado == filtro.idEstado);
            if (filtro.idTipoGestion.HasValue) q = q.Where(g => g.idTipoGestion == filtro.idTipoGestion);
            if (!string.IsNullOrWhiteSpace(filtro.modalidadSalida))
            {
                var modalidad = filtro.modalidadSalida.Trim();
                q = q.Where(g => g.modalidadSalida == modalidad);
            }
            if (filtro.desde.HasValue)
            {
                var desde = filtro.desde.Value.ToDateTime(TimeOnly.MinValue);
                q = q.Where(g => g.fechaRegistro >= desde);
            }
            if (filtro.hasta.HasValue)
            {
                var hastaExclusivo = filtro.hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                q = q.Where(g => g.fechaRegistro < hastaExclusivo);
            }
            if (!string.IsNullOrWhiteSpace(filtro.texto))
            {
                var texto = filtro.texto.Trim();
                q = q.Where(g =>
                    (g.idTipoGestionNavigation.prefijo + g.idGestion.ToString()).Contains(texto) ||
                    g.destinatario.Contains(texto) ||
                    g.numeroDocumento.Contains(texto) ||
                    g.detalle.Contains(texto));
            }

            var lista = await q.OrderByDescending(g => g.idGestion)
                .Select(Proyeccion<GestionLogisticaListaDto>())
                .ToListAsync(ct);
            await CargarHorariosAsync(lista, ct);
            return lista;
        }

        public async Task<List<GestionLogisticaListaDto>> ListarPendientesAsync(string usuario, CancellationToken ct)
        {
            var todas = await _permisos.TieneAccesoAsync(usuario, SubModuloLogistica.GirasRuta, AccionPermiso.Leer, ct);
            if (!todas && !await _permisos.TieneAccesoAsync(usuario, SubModuloLogistica.Traslados, AccionPermiso.Leer, ct))
                throw new LogisticaProhibidoException("No tienes permiso para esta acción.");

            var lista = await _context.gestionLogistica.AsNoTracking()
                .Where(g => (todas || g.idTipoGestion == TipoGestion.Traslado) && g.idEstado == EstadoGestion.Pendiente && g.modalidadSalida == ValoresGestion.SalidaGira
                            && !g.cancelado && !g.archivado)
                .OrderByDescending(g => g.idGestion)
                .Select(Proyeccion<GestionLogisticaListaDto>())
                .ToListAsync(ct);
            await CargarHorariosAsync(lista, ct);
            return lista;
        }

        public async Task<List<GestionLogisticaListaDto>> ListarDeGiraAsync(int idGira, CancellationToken ct)
        {
            var lista = await _context.giraGestion.AsNoTracking()
                .Where(p => p.idGira == idGira)
                .OrderBy(p => p.orden).ThenBy(p => p.idGiraGestion)
                .Select(p => p.idGestionNavigation)
                .Select(Proyeccion<GestionLogisticaListaDto>())
                .ToListAsync(ct);
            await CargarHorariosAsync(lista, ct);
            return lista;
        }

        public async Task<GestionLogisticaDto?> ObtenerAsync(int idGestion, CancellationToken ct)
        {
            var dto = await _context.gestionLogistica.AsNoTracking()
                .Where(g => g.idGestion == idGestion)
                .Select(Proyeccion<GestionLogisticaDto>())
                .FirstOrDefaultAsync(ct);
            if (dto is null) return null;

            await CargarHorariosAsync(new List<GestionLogisticaDto> { dto }, ct);

            var nombres = await _context.gestionLogistica.AsNoTracking()
                .Where(g => g.idGestion == idGestion)
                .Select(g => new
                {
                    registrado = (g.registradoPorNavigation.nombres ?? "") + " " + (g.registradoPorNavigation.apellidos ?? ""),
                    actualizado = g.actualizadoPor == null ? null
                        : (g.actualizadoPorNavigation.nombres ?? "") + " " + (g.actualizadoPorNavigation.apellidos ?? "")
                })
                .FirstAsync(ct);
            dto.nombreRegistradoPor = nombres.registrado.Trim();
            dto.nombreActualizadoPor = nombres.actualizado?.Trim();

            dto.entregasPt = await _context.gestionEntregaPt.AsNoTracking()
                .Where(e => e.idGestion == idGestion)
                .OrderBy(e => e.idEntregaPt)
                .Select(e => new EntregaPtGestionDto
                {
                    idEntregaPt = e.idEntregaPt,
                    oF = e.idEntregaPtNavigation.of,
                    // Las dos columnas tienen intercalación distinta y SQL Server no las combina sin igualarlas
                    producto = e.idEntregaPtNavigation.nombreAlternoArticulo
                        ?? EF.Functions.Collate(e.idEntregaPtNavigation.ofNavigation.productoOf, "Modern_Spanish_CI_AS"),
                    cantidad = e.cantidad
                })
                .ToListAsync(ct);

            var idParadaActual = dto.paradaActual?.idGiraGestion;
            dto.intentos = await _context.giraGestion.AsNoTracking()
                .Where(p => p.idGestion == idGestion
                            && p.idGiraNavigation.idEstado != EstadoGira.Cancelada
                            && (idParadaActual == null || p.idGiraGestion != idParadaActual))
                .OrderBy(p => p.idGiraNavigation.fechaGira).ThenBy(p => p.idGiraGestion)
                .Select(p => new IntentoGestionDto
                {
                    idGira = p.idGira,
                    fechaGira = p.idGiraNavigation.fechaGira,
                    idEstadoParada = p.idEstado,
                    motivo = p.idMotivoNoRealizadaNavigation.nombre ?? p.comentarioResultado
                })
                .ToListAsync(ct);

            return dto;
        }

        /// <summary>
        /// Proyección común de lista y detalle (un SELECT). El horario se carga aparte porque TimeOnly → "HH:mm"
        /// se arma en memoria.
        /// </summary>
        private static Expression<Func<gestionLogistica, T>> Proyeccion<T>() where T : GestionLogisticaListaDto, new() =>
            g => new T
            {
                idGestion = g.idGestion,
                codigo = g.idTipoGestionNavigation.prefijo + g.idGestion.ToString(),
                idTipoGestion = g.idTipoGestion,
                nombreTipoGestion = g.idTipoGestionNavigation.nombre,
                idSubtipo = g.idSubtipo,
                nombreSubtipo = g.idSubtipoNavigation.nombre,
                modalidadSalida = g.modalidadSalida,
                sapObjType = g.sapObjType,
                sapDocEntry = g.sapDocEntry,
                sapCardCode = g.sapCardCode,
                tipoDocumento = g.tipoDocumento,
                numeroDocumento = g.numeroDocumento,
                capturaManual = g.capturaManual,
                destinatario = g.destinatario,
                direccion = g.direccion,
                latitud = g.latitud,
                longitud = g.longitud,
                contacto = g.contacto,
                telefonoContacto = g.telefonoContacto,
                fechaCompromiso = g.fechaCompromiso,
                detalle = g.detalle,
                instrucciones = g.instrucciones,
                pesoKg = g.pesoKg,
                bultos = g.bultos,
                montoDocumento = g.montoDocumento,
                modalidadPago = g.modalidadPago,
                plazoCreditoDias = g.plazoCreditoDias,
                montoCobrar = g.montoCobrar,
                aceptaEfectivo = g.aceptaEfectivo,
                aceptaCheque = g.aceptaCheque,
                aceptaTransferencia = g.aceptaTransferencia,
                esperaQuedan = g.esperaQuedan,
                montoPagar = g.montoPagar,
                formaPago = g.formaPago,
                accionQuedan = g.accionQuedan,
                idVehiculoMantenimiento = g.idVehiculoMantenimiento,
                codigoVehiculoMantenimiento = g.idVehiculoMantenimientoNavigation.codigo,
                vehiculoQuedaEnTaller = g.vehiculoQuedaEnTaller,
                idEstado = g.idEstado,
                nombreEstado = g.idEstadoNavigation.nombreEstado,
                diasPendiente = g.idEstado == EstadoGestion.Pendiente
                    ? EF.Functions.DateDiffDay(g.fechaRegistro, DateTime.Now)
                    : 0,
                paradaActual = g.giraGestion
                    .Where(p => (g.idEstado == EstadoGestion.Asignada || g.idEstado == EstadoGestion.Realizada
                                 || g.idEstado == EstadoGestion.NoRealizada)
                                && p.idGiraNavigation.idEstado != EstadoGira.Cancelada)
                    .OrderByDescending(p => p.idGiraGestion)
                    .Select(p => new ParadaActualDto { idGira = p.idGira, idGiraGestion = p.idGiraGestion })
                    .FirstOrDefault(),
                registradoPor = g.registradoPor,
                fechaRegistro = g.fechaRegistro,
                actualizadoPor = g.actualizadoPor,
                fechaActualizacion = g.fechaActualizacion,
                cancelado = g.cancelado,
                archivado = g.archivado
            };

        private async Task CargarHorariosAsync<T>(List<T> gestiones, CancellationToken ct) where T : GestionLogisticaListaDto
        {
            if (gestiones.Count == 0) return;
            var ids = gestiones.Select(g => g.idGestion).ToList();

            var franjas = await _context.horarioGestion.AsNoTracking()
                .Where(h => ids.Contains(h.idGestion))
                .OrderBy(h => h.diaSemana).ThenBy(h => h.horaInicio)
                .Select(h => new { h.idGestion, h.diaSemana, h.horaInicio, h.horaFin })
                .ToListAsync(ct);

            var porGestion = franjas.ToLookup(h => h.idGestion);
            foreach (var g in gestiones)
            {
                g.horario = porGestion[g.idGestion]
                    .Select(h => new HorarioGestionDto
                    {
                        diaSemana = h.diaSemana,
                        horaInicio = HoraLogistica.Formato(h.horaInicio),
                        horaFin = HoraLogistica.Formato(h.horaFin)
                    })
                    .ToList();
            }
        }

        // ---------------------------------------------------------------- Escritura

        public async Task<(int idGestion, string codigo, string mensaje)> CrearAsync(
            AddGestionLogisticaDto dto, string usuario, CancellationToken ct)
        {
            var modalidad = Canonico(dto.modalidadSalida, ValoresGestion.ModalidadesSalida) ?? ValoresGestion.SalidaGira;
            var tipo = await ValidarAsync(dto, null, exigirPermisoManual: dto.capturaManual, usuario, ct);

            var ahora = DateTime.Now;
            var entidad = new gestionLogistica
            {
                modalidadSalida = modalidad,
                // Sin gira (retiro, exportación, traslado a bodega) no hay parada que registrar: queda realizada.
                idEstado = modalidad == ValoresGestion.SalidaGira ? EstadoGestion.Pendiente : EstadoGestion.Realizada,
                tipoReporte = TipoReporteLogistica.Gestion,
                registradoPor = usuario,
                fechaRegistro = ahora
            };
            Aplicar(entidad, dto);
            foreach (var h in NuevosHorarios(dto.horario)) entidad.horarioGestion.Add(h);
            foreach (var e in dto.entregasPt ?? new()) entidad.gestionEntregaPt.Add(new gestionEntregaPt { idEntregaPt = e.idEntregaPt, cantidad = e.cantidad });

            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            _context.gestionLogistica.Add(entidad);
            await _context.SaveChangesAsync(ct);

            _context.bitacoraGestion.Add(new bitacoraGestion
            {
                idGestion = entidad.idGestion,
                idTipoEvento = EventoBitacoraLogistica.Creacion,
                estadoNuevo = entidad.idEstado,
                usuario = usuario,
                fecha = ahora
            });
            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var codigo = tipo.prefijo + entidad.idGestion;
            var mensaje = modalidad == ValoresGestion.SalidaGira
                ? "Quedó pendiente para asignarse a una gira."
                : $"Se registró como {modalidad.ToLowerInvariant()} y quedó realizada.";
            return (entidad.idGestion, codigo, mensaje);
        }

        public async Task ActualizarAsync(int idGestion, UpdateGestionLogisticaDto dto, string usuario, CancellationToken ct)
        {
            // Siempre se bloquea primero la gira y después la gestión, como en GiraRutaService.
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            var idGira = await GiraPorSalirAsync(idGestion, ct);
            var gira = idGira is null ? null : await _context.BloquearGiraAsync(idGira.Value, ct);
            await _context.gestionLogistica
                .FromSqlInterpolated($"SELECT * FROM dbo.gestionLogistica WITH (UPDLOCK, ROWLOCK) WHERE idGestion = {idGestion}")
                .AsNoTracking().Select(g => g.idGestion).ToListAsync(ct);

            var entidad = await _context.gestionLogistica
                .Include(g => g.horarioGestion)
                .Include(g => g.gestionEntregaPt)
                .AsSplitQuery()
                .FirstOrDefaultAsync(g => g.idGestion == idGestion, ct)
                ?? throw new LogisticaNoEncontradoException("La gestión no existe.");

            if (entidad.cancelado || entidad.idEstado == EstadoGestion.Cancelada)
                throw new LogisticaReglaException("Una gestión cancelada no se puede editar.");

            // Una pendiente que ya pasó por una gira (se reintentó) sí se edita: no va en ninguna.
            var enCurso = entidad.idEstado != EstadoGestion.Pendiente && await _context.giraGestion.AnyAsync(p =>
                p.idGestion == idGestion && EstadosGiraEnCurso.Contains(p.idGiraNavigation.idEstado), ct);
            if (enCurso)
                throw new LogisticaReglaException("La gestión está en una gira en ruta o ya cerrada y no se puede editar.");
            if (await GiraPorSalirAsync(idGestion, ct) != idGira)
                throw new LogisticaConflictoException("La gestión acaba de cambiar de gira. Actualiza e intenta de nuevo.");
            var bloqueosAntes = await BloqueosAsync(gira, ct);

            // Pasar a captura manual pide el permiso; si ya era manual, no.
            // El saldo de una entrega parcial comparte el documento con la original: solo se revisa si lo cambian.
            var mismoDocumento = !entidad.capturaManual && entidad.sapObjType == dto.sapObjType && entidad.sapDocEntry == dto.sapDocEntry;
            await ValidarAsync(dto, idGestion, exigirPermisoManual: dto.capturaManual && !entidad.capturaManual, usuario, ct, mismoDocumento);

            Aplicar(entidad, dto);
            entidad.actualizadoPor = usuario;
            entidad.fechaActualizacion = DateTime.Now;

            _context.horarioGestion.RemoveRange(entidad.horarioGestion);
            foreach (var h in NuevosHorarios(dto.horario)) entidad.horarioGestion.Add(h);

            if (dto.entregasPt is not null)
            {
                // La llave es (idGestion, idEntregaPt): se compara en lugar de borrar y volver a agregar la misma llave.
                var nuevas = dto.entregasPt.ToDictionary(e => e.idEntregaPt);
                foreach (var actual in entidad.gestionEntregaPt.ToList())
                {
                    if (nuevas.Remove(actual.idEntregaPt, out var cambio)) actual.cantidad = cambio.cantidad;
                    else _context.gestionEntregaPt.Remove(actual);
                }
                foreach (var e in nuevas.Values)
                    entidad.gestionEntregaPt.Add(new gestionEntregaPt { idEntregaPt = e.idEntregaPt, cantidad = e.cantidad });
            }

            await _context.SaveChangesAsync(ct);

            // Solo cuentan los bloqueos que trae este cambio: uno anterior no impide corregir, por ejemplo, el teléfono.
            var bloqueos = (await BloqueosAsync(gira, ct)).Except(bloqueosAntes).ToList();
            if (bloqueos.Count > 0) // sin commit: la transacción se revierte
                throw new LogisticaBloqueosException($"La gestión está en la gira {idGira}, ya asignada, y el cambio tiene bloqueos.", bloqueos);
            await tx.CommitAsync(ct);
        }

        /// <summary>Gira en Borrador o Asignada que lleva la gestión. null si no va en ninguna.</summary>
        private Task<int?> GiraPorSalirAsync(int idGestion, CancellationToken ct) =>
            _context.giraGestion
                .Where(p => p.idGestion == idGestion && p.idGestionNavigation.idEstado == EstadoGestion.Asignada
                            && (p.idGiraNavigation.idEstado == EstadoGira.Borrador || p.idGiraNavigation.idEstado == EstadoGira.Asignada))
                .Select(p => (int?)p.idGira)
                .FirstOrDefaultAsync(ct);

        /// <summary>Vacía si no hay gira o está en Borrador: esa se valida al confirmarla.</summary>
        private async Task<List<string>> BloqueosAsync(giraRuta? gira, CancellationToken ct)
        {
            if (gira?.idEstado != EstadoGira.Asignada) return new List<string>();
            var (resultado, _) = await _context.ValidarGiraAsync(gira, await ListarDeGiraAsync(gira.idGira, ct), ct);
            return resultado.Bloqueos;
        }

        public async Task CancelarAsync(int idGestion, CancelarGestionDto dto, string usuario, CancellationToken ct)
        {
            var entidad = await _context.gestionLogistica.FirstOrDefaultAsync(g => g.idGestion == idGestion, ct)
                ?? throw new LogisticaNoEncontradoException("La gestión no existe.");

            if (entidad.idEstado == EstadoGestion.Cancelada || entidad.cancelado)
                throw new LogisticaConflictoException("La gestión ya está cancelada.");
            if (entidad.idEstado != EstadoGestion.Pendiente)
                throw new LogisticaReglaException("Solo se puede cancelar una gestión pendiente. Si está en una gira, quítala primero.");

            var ahora = DateTime.Now;
            var anterior = entidad.idEstado;
            entidad.idEstado = EstadoGestion.Cancelada;
            entidad.cancelado = true;
            entidad.actualizadoPor = usuario;
            entidad.fechaActualizacion = ahora;

            _context.bitacoraGestion.Add(new bitacoraGestion
            {
                idGestion = idGestion,
                idTipoEvento = EventoBitacoraLogistica.CambioEstado,
                comentario = dto.motivo!.Trim(),
                estadoAnterior = anterior,
                estadoNuevo = EstadoGestion.Cancelada,
                usuario = usuario,
                fecha = ahora
            });

            await _context.SaveChangesAsync(ct); // estado y bitácora en la misma transacción implícita
        }

        public async Task ReintentarAsync(int idGestion, ReintentarGestionDto dto, string usuario, CancellationToken ct)
        {
            var entidad = await _context.gestionLogistica.FirstOrDefaultAsync(g => g.idGestion == idGestion, ct)
                ?? throw new LogisticaNoEncontradoException("La gestión no existe.");
            if (entidad.idEstado != EstadoGestion.NoRealizada || entidad.cancelado)
                throw new LogisticaConflictoException("Solo se puede reintentar una gestión no realizada.");

            var ahora = DateTime.Now;
            entidad.idEstado = EstadoGestion.Pendiente;
            if (dto.fechaCompromiso.HasValue) entidad.fechaCompromiso = dto.fechaCompromiso;
            entidad.actualizadoPor = usuario;
            entidad.fechaActualizacion = ahora;
            _context.bitacoraGestion.Add(new bitacoraGestion
            {
                idGestion = idGestion,
                idTipoEvento = EventoBitacoraLogistica.GestionReintentada,
                comentario = Limpio(dto.comentario) ?? "Volvió a pendientes",
                estadoAnterior = EstadoGestion.NoRealizada,
                estadoNuevo = EstadoGestion.Pendiente,
                usuario = usuario,
                fecha = ahora
            });
            await _context.SaveChangesAsync(ct); // estado y bitácora en la misma transacción implícita
        }

        // ---------------------------------------------------------------- Reglas

        private sealed record TipoGestionInfo(string prefijo, bool llevaPeso, bool permiteManual);

        /// <summary>Reglas que dependen de la base. Las de forma y rango están en GestionLogisticaValidators.</summary>
        private async Task<TipoGestionInfo> ValidarAsync(GuardarGestionLogisticaDto dto, int? idActual,
            bool exigirPermisoManual, string usuario, CancellationToken ct, bool mismoDocumento = false)
        {
            var tipo = await _context.tipoGestionLogistica.AsNoTracking()
                .Where(t => t.idTipoGestion == dto.idTipoGestion && t.activo)
                .Select(t => new TipoGestionInfo(t.prefijo, t.llevaPeso, t.permiteManual))
                .FirstOrDefaultAsync(ct)
                ?? throw new LogisticaReglaException("El tipo de gestión no existe o está inactivo.");

            if (dto.idSubtipo.HasValue)
            {
                var subtipoValido = await _context.subtipoGestionLogistica.AnyAsync(s =>
                    s.idSubtipo == dto.idSubtipo && s.idTipoGestion == dto.idTipoGestion && s.activo, ct);
                if (!subtipoValido)
                    throw new LogisticaReglaException("El subtipo no existe, está inactivo o no pertenece al tipo de gestión.");
            }

            if (dto.capturaManual)
            {
                if (!tipo.permiteManual)
                    throw new LogisticaReglaException("Este tipo de gestión necesita un documento de SAP; no admite captura manual.");
                if (exigirPermisoManual &&
                    !await _permisos.TienePermisoEspecificoAsync(usuario, SubModuloLogistica.Gestiones, PermisoLogistica.CapturaManual, ct))
                    throw new LogisticaProhibidoException("No tienes permiso para registrar gestiones sin documento de SAP.");
            }
            else if (!mismoDocumento)
            {
                var otra = await _context.gestionLogistica.AsNoTracking()
                    .Where(g => g.sapObjType == dto.sapObjType && g.sapDocEntry == dto.sapDocEntry
                                && !g.cancelado && g.idEstado != EstadoGestion.Cancelada
                                && (idActual == null || g.idGestion != idActual))
                    .Select(g => g.idTipoGestionNavigation.prefijo + g.idGestion.ToString())
                    .FirstOrDefaultAsync(ct);
                if (otra is not null)
                    throw new LogisticaConflictoException($"Ese documento de SAP ya está en la gestión {otra}.");
            }

            if (dto.pesoKg.HasValue && !tipo.llevaPeso)
                throw new LogisticaReglaException("Este tipo de gestión no lleva peso.");

            if (dto.idVehiculoMantenimiento.HasValue &&
                !await _context.vehiculo.AnyAsync(v => v.idVehiculo == dto.idVehiculoMantenimiento, ct))
                throw new LogisticaReglaException("El vehículo de mantenimiento no existe.");

            if (dto.entregasPt is { Count: > 0 })
            {
                var ids = dto.entregasPt.Select(e => e.idEntregaPt).Distinct().ToList();
                var existentes = await _context.entregasProductoTerminado.CountAsync(e => ids.Contains(e.idEntregaPt), ct);
                if (existentes != ids.Count)
                    throw new LogisticaReglaException("Alguna de las entregas de PT no existe.");
            }

            return tipo;
        }

        /// <summary>Copia los campos editables. Textos sin espacios sobrantes; las listas, con el valor exacto del CHECK.</summary>
        private static void Aplicar(gestionLogistica g, GuardarGestionLogisticaDto dto)
        {
            g.idTipoGestion = dto.idTipoGestion;
            g.idSubtipo = dto.idSubtipo;
            g.capturaManual = dto.capturaManual;
            g.sapObjType = dto.capturaManual ? null : dto.sapObjType;
            g.sapDocEntry = dto.capturaManual ? null : dto.sapDocEntry;
            g.sapCardCode = dto.capturaManual ? null : Limpio(dto.sapCardCode);
            g.tipoDocumento = Limpio(dto.tipoDocumento);
            g.numeroDocumento = Limpio(dto.numeroDocumento);
            g.destinatario = dto.destinatario!.Trim();
            g.direccion = Limpio(dto.direccion);
            g.latitud = dto.latitud;
            g.longitud = dto.longitud;
            g.contacto = Limpio(dto.contacto);
            g.telefonoContacto = Limpio(dto.telefonoContacto);
            g.fechaCompromiso = dto.fechaCompromiso;
            g.detalle = Limpio(dto.detalle);
            g.instrucciones = Limpio(dto.instrucciones);
            g.pesoKg = dto.pesoKg;
            g.bultos = Limpio(dto.bultos);
            g.montoDocumento = dto.montoDocumento;
            g.modalidadPago = Canonico(dto.modalidadPago, ValoresGestion.ModalidadesPago);
            g.plazoCreditoDias = dto.plazoCreditoDias;
            g.montoCobrar = dto.montoCobrar;
            g.aceptaEfectivo = dto.aceptaEfectivo;
            g.aceptaCheque = dto.aceptaCheque;
            g.aceptaTransferencia = dto.aceptaTransferencia;
            g.esperaQuedan = dto.esperaQuedan;
            g.montoPagar = dto.montoPagar;
            g.formaPago = Canonico(dto.formaPago, ValoresGestion.FormasPago);
            g.accionQuedan = Canonico(dto.accionQuedan, ValoresGestion.AccionesQuedan);
            g.idVehiculoMantenimiento = dto.idVehiculoMantenimiento;
            g.vehiculoQuedaEnTaller = dto.vehiculoQuedaEnTaller;
        }

        private static IEnumerable<horarioGestion> NuevosHorarios(IEnumerable<HorarioGestionDto> franjas) =>
            franjas.Select(f =>
            {
                HoraLogistica.TryParse(f.horaInicio, out var inicio);
                HoraLogistica.TryParse(f.horaFin, out var fin);
                return new horarioGestion { diaSemana = (byte)f.diaSemana, horaInicio = inicio, horaFin = fin };
            });

        private static string? Limpio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

        private static string? Canonico(string? valor, string[] permitidos) =>
            string.IsNullOrWhiteSpace(valor)
                ? null
                : permitidos.First(p => string.Equals(p, valor.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
