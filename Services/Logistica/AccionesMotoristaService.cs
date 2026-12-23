using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Models;
using Sistema_Produccion_3_Backend.Services.Anexos;
using Sistema_Produccion_3_Backend.Services.Permisos;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    /// <summary>
    /// Lo que registra el motorista desde la app. Solo sobre sus giras. Cada acción guarda datos, estado, anexos y
    /// bitácora en una transacción, no se duplica si llega otra vez con el mismo uuidDispositivo, y devuelve la
    /// gira actualizada (el mismo DTO de "actual").
    /// </summary>
    public interface IAccionesMotoristaService
    {
        Task<GiraMotoristaDto> ConfirmarCargaAsync(int idGira, ConfirmarCargaDto dto, string usuario, CancellationToken ct);
        /// <summary>Se puede corregir hasta que portería autorice la salida.</summary>
        Task<GiraMotoristaDto> RegistrarArranqueAsync(int idGira, ArranqueDto dto, IFormFile foto, string usuario, CancellationToken ct);
        Task<GiraMotoristaDto> RegistrarLlegadaAsync(int idGira, int idParada, LlegadaDto dto, string usuario, CancellationToken ct);
        Task<GiraMotoristaDto> VerificarDocumentoAsync(int idGira, int idParada, VerificarDocumentoDto dto, string usuario, CancellationToken ct);
        /// <summary>Cierra la parada y su gestión. Una entrega parcial crea la gestión del saldo.</summary>
        Task<GiraMotoristaDto> RegistrarResultadoAsync(int idGira, int idParada, ResultadoParadaDto dto, IFormFile? firma,
            IFormFile? foto, string usuario, CancellationToken ct);
        Task<GiraMotoristaDto> AgregarGastoAsync(int idGira, AddGastoGiraDto dto, string usuario, CancellationToken ct);
        Task<GiraMotoristaDto> ReportarIncidenciaAsync(int idGira, AddIncidenciaGiraDto dto, string usuario, CancellationToken ct);
        Task<GiraMotoristaDto> PasarPendientesAsync(int idGira, bool pasar, string usuario, CancellationToken ct);
        /// <summary>En ruta → Pendiente de liquidación. Con pasarPendientes, las no realizadas vuelven a Pendiente.</summary>
        Task<GiraMotoristaDto> CerrarAsync(int idGira, CierreGiraDto dto, IFormFile foto, string usuario, CancellationToken ct);
    }

    public class AccionesMotoristaService : IAccionesMotoristaService
    {
        private readonly base_nuevaContext _context;
        private readonly IGiraMotoristaService _giras;
        private readonly IAnexoService _anexos;
        private readonly IPermisoService _permisos;

        public AccionesMotoristaService(base_nuevaContext context, IGiraMotoristaService giras, IAnexoService anexos,
            IPermisoService permisos)
        {
            _context = context;
            _giras = giras;
            _anexos = anexos;
            _permisos = permisos;
        }

        // ---------------------------------------------------------------- Antes de salir

        public Task<GiraMotoristaDto> ConfirmarCargaAsync(int idGira, ConfirmarCargaDto dto, string usuario, CancellationToken ct) =>
            EjecutarAsync(idGira, null, EventoBitacoraLogistica.CargaConfirmada, dto, usuario, async gira =>
            {
                ExigirEstado(gira, EstadoGira.Asignada, "La carga solo se confirma en una gira asignada.");
                if (gira.fechaCarga.HasValue) throw new LogisticaConflictoException("La carga ya está confirmada.");

                var paradas = await _context.giraGestion.Where(p => p.idGira == idGira).ToListAsync(ct);
                var revisadas = dto.idsParadaCargada!.ToHashSet();
                if (!revisadas.SetEquals(paradas.Select(p => p.idGiraGestion)))
                    throw new LogisticaReglaException("Las paradas revisadas no coinciden con las de la gira. Actualiza la gira y revisa la carga completa.");

                var ahora = DateTime.Now;
                foreach (var p in paradas)
                {
                    p.cargada = true;
                    Actualizada(p, usuario, ahora);
                }
                gira.fechaCarga = Hora(dto, gira.fechaRegistro, ahora);
                gira.cargadoPor = usuario;
                Actualizada(gira, usuario, ahora);
                Registrar(dto, idGira, EventoBitacoraLogistica.CargaConfirmada, usuario, ahora,
                    paradas.Count == 1 ? "1 gestión revisada" : $"{paradas.Count} gestiones revisadas");
            }, ct);

        public Task<GiraMotoristaDto> RegistrarArranqueAsync(int idGira, ArranqueDto dto, IFormFile foto, string usuario, CancellationToken ct)
        {
            _anexos.Validar(TipoEntidadAnexo.GiraRuta, foto);
            return EjecutarAsync(idGira, null, EventoBitacoraLogistica.ArranqueRegistrado, dto, usuario, async gira =>
            {
                ExigirEstado(gira, EstadoGira.Asignada, "El arranque solo se registra antes de salir, en una gira asignada.");
                if (gira.fechaCarga is null) throw new LogisticaConflictoException("Confirma la carga antes de registrar el arranque.");

                var ultimoKm = await _context.UltimoKmAsync(gira.idVehiculo, idGira, ct);
                if (dto.kmInicial < ultimoKm)
                    throw new LogisticaReglaException($"El kilometraje es menor que el último registro del vehículo ({Numero(ultimoKm.Value)} km).");
                await ExigirQueQuepaAsync(gira.idVehiculo, dto.galonesSalida, ct);

                var ahora = DateTime.Now;
                var correccion = gira.fechaArranque.HasValue;
                gira.fechaArranque = Hora(dto, gira.fechaCarga.Value, ahora);
                gira.kmInicial = dto.kmInicial;
                gira.galonesSalida = dto.galonesSalida ?? 0m;
                gira.montoCombustibleSalida = dto.montoCombustibleSalida ?? 0m;
                gira.nivelCombustibleSalida = dto.nivelCombustibleSalida;
                Actualizada(gira, usuario, ahora);
                Registrar(dto, idGira, EventoBitacoraLogistica.ArranqueRegistrado, usuario, ahora,
                    $"{(correccion ? "Corrección: " : "")}{Numero(dto.kmInicial!.Value)} km");
                await _anexos.GuardarAsync(TipoEntidadAnexo.GiraRuta, idGira, foto, usuario, "Tablero en el arranque", ct);
            }, ct);
        }

        // ---------------------------------------------------------------- Paradas

        public Task<GiraMotoristaDto> RegistrarLlegadaAsync(int idGira, int idParada, LlegadaDto dto, string usuario, CancellationToken ct) =>
            EjecutarAsync(idGira, idParada, EventoBitacoraLogistica.LlegadaPunto, dto, usuario, async gira =>
            {
                ExigirEnRuta(gira);
                var parada = await ParadaAsync(idGira, idParada, ct);
                if (parada.idEstado != EstadoParada.Programada) throw new LogisticaConflictoException("La llegada a esta parada ya está registrada.");

                var ahora = DateTime.Now;
                var gestion = parada.idGestionNavigation;
                parada.idEstado = EstadoParada.EnElPunto;
                parada.fechaLlegada = Hora(dto, gira.fechaSalidaReal ?? gira.fechaRegistro, ahora);
                parada.latitudLlegada = dto.latitud;
                parada.longitudLlegada = dto.longitud;
                parada.distanciaMetros = ReglasParada.Distancia(gestion.latitud, gestion.longitud, dto.latitud, dto.longitud);
                Actualizada(parada, usuario, ahora);
                Registrar(dto, idGira, EventoBitacoraLogistica.LlegadaPunto, usuario, ahora,
                    Codigo(gestion) + (parada.distanciaMetros is int m ? $" a {Numero(m)} m del punto" : ""),
                    EstadoParada.Programada, EstadoParada.EnElPunto, idParada);
            }, ct);

        public Task<GiraMotoristaDto> VerificarDocumentoAsync(int idGira, int idParada, VerificarDocumentoDto dto, string usuario, CancellationToken ct) =>
            EjecutarAsync(idGira, idParada, EventoBitacoraLogistica.DocumentoVerificado, dto, usuario, async gira =>
            {
                ExigirEnRuta(gira);
                var parada = await ParadaAsync(idGira, idParada, ct);
                var gestion = parada.idGestionNavigation;
                if (string.IsNullOrWhiteSpace(gestion.numeroDocumento))
                    throw new LogisticaReglaException("Esta parada no lleva documento.");
                if (!ReglasParada.DocumentoCoincide(gestion.numeroDocumento, dto.codigo!))
                    throw new LogisticaReglaException($"No coincide con {gestion.tipoDocumento} {gestion.numeroDocumento}. Revisa el número.");
                if (parada.documentoVerificado) return;

                var ahora = DateTime.Now;
                parada.documentoVerificado = true;
                Actualizada(parada, usuario, ahora);
                Registrar(dto, idGira, EventoBitacoraLogistica.DocumentoVerificado, usuario, ahora,
                    $"{Codigo(gestion)}: {gestion.tipoDocumento} {gestion.numeroDocumento}", idParada: idParada);
            }, ct);

        public Task<GiraMotoristaDto> RegistrarResultadoAsync(int idGira, int idParada, ResultadoParadaDto dto, IFormFile? firma,
            IFormFile? foto, string usuario, CancellationToken ct)
        {
            var realizada = dto.realizada == true;
            if (realizada && firma is null && foto is null) throw new AnexoInvalidoException("Falta la firma o la foto de la parada.");
            if (realizada && firma is not null && string.IsNullOrWhiteSpace(dto.nombreReceptor))
                throw new LogisticaReglaException("Escribe el nombre de quien firma.");
            if (firma is not null) _anexos.Validar(TipoEntidadAnexo.GiraGestion, firma);
            if (foto is not null) _anexos.Validar(TipoEntidadAnexo.GiraGestion, foto);

            return EjecutarAsync(idGira, idParada, EventoBitacoraLogistica.ResultadoParada, dto, usuario, async gira =>
            {
                ExigirEnRuta(gira);
                var parada = await ParadaAsync(idGira, idParada, ct);
                if (parada.idEstado == EstadoParada.Programada) throw new LogisticaConflictoException("Registra la llegada antes del resultado.");
                if (parada.idEstado != EstadoParada.EnElPunto) throw new LogisticaConflictoException("El resultado de esta parada ya está registrado.");

                var gestion = parada.idGestionNavigation;
                var ahora = DateTime.Now;
                string resumen;
                if (realizada)
                {
                    ReglasParada.AplicarValores(parada, gestion, dto);
                    parada.nombreReceptor = Limpio(dto.nombreReceptor);
                    resumen = parada.entregaParcial ? "entrega parcial" : "realizada";
                }
                else
                {
                    var motivo = await _context.motivoNoRealizada.AsNoTracking()
                        .FirstOrDefaultAsync(m => m.idMotivo == dto.idMotivoNoRealizada, ct)
                        ?? throw new LogisticaReglaException("El motivo no existe.");
                    parada.idMotivoNoRealizada = motivo.idMotivo;
                    resumen = $"no realizada, {motivo.nombre}";
                }

                parada.comentarioResultado = Limpio(dto.comentarioResultado);
                parada.fechaResultado = Hora(dto, parada.fechaLlegada ?? gira.fechaRegistro, ahora);
                parada.idEstado = realizada ? EstadoParada.Realizada : EstadoParada.NoRealizada;
                Actualizada(parada, usuario, ahora);

                var codigo = Codigo(gestion);
                var estadoGestion = gestion.idEstado;
                gestion.idEstado = realizada ? EstadoGestion.Realizada : EstadoGestion.NoRealizada;
                Actualizada(gestion, usuario, ahora);
                RegistrarGestion(gestion.idGestion, idGira, EventoBitacoraLogistica.ResultadoParada, resumen,
                    estadoGestion, gestion.idEstado, usuario, ahora);

                if (parada.entregaParcial)
                {
                    await _context.Entry(gestion).Collection(g => g.horarioGestion).LoadAsync(ct);
                    var saldo = ReglasParada.Saldo(gestion, parada.montoCobrado, codigo, usuario, ahora);
                    _context.gestionLogistica.Add(saldo);
                    await _context.SaveChangesAsync(ct); // da el idGestion del saldo
                    var codigoSaldo = gestion.idTipoGestionNavigation.prefijo + saldo.idGestion;
                    RegistrarGestion(saldo.idGestion, idGira, EventoBitacoraLogistica.Creacion,
                        $"Saldo de la entrega parcial {codigo}", null, EstadoGestion.Pendiente, usuario, ahora);
                    resumen += $"; el saldo quedó en {codigoSaldo}";
                }

                Registrar(dto, idGira, EventoBitacoraLogistica.ResultadoParada, usuario, ahora, $"{codigo}: {resumen}",
                    EstadoParada.EnElPunto, parada.idEstado, idParada);
                if (firma is not null)
                    await _anexos.GuardarAsync(TipoEntidadAnexo.GiraGestion, idParada, firma, usuario, "Firma de quien recibe", ct);
                if (foto is not null)
                    await _anexos.GuardarAsync(TipoEntidadAnexo.GiraGestion, idParada, foto, usuario, "Foto de la parada", ct);
            }, ct);
        }

        // ---------------------------------------------------------------- Gastos e incidencias

        public Task<GiraMotoristaDto> AgregarGastoAsync(int idGira, AddGastoGiraDto dto, string usuario, CancellationToken ct) =>
            EjecutarAsync(idGira, null, EventoBitacoraLogistica.GastoRegistrado, dto, usuario, async gira =>
            {
                ExigirEnRuta(gira);
                var concepto = await _context.conceptoGasto.AsNoTracking().FirstOrDefaultAsync(c => c.idConcepto == dto.idConcepto, ct)
                    ?? throw new LogisticaReglaException("El concepto de gasto no existe.");
                var descripcion = Limpio(dto.descripcion);
                if (concepto.idConcepto == ConceptoGasto.Otro && descripcion is null)
                    throw new LogisticaReglaException("Describe el gasto.");
                var texto = descripcion is null ? concepto.nombre : $"{concepto.nombre}: {descripcion}";
                if (texto.Length > 100) throw new LogisticaReglaException("La descripción del gasto es demasiado larga.");

                var ahora = DateTime.Now;
                _context.gastoGira.Add(new gastoGira
                {
                    idGira = idGira,
                    concepto = texto,
                    monto = dto.monto!.Value,
                    uuidDispositivo = dto.uuidDispositivo,
                    registradoPor = usuario,
                    fechaRegistro = Hora(dto, gira.fechaSalidaReal ?? gira.fechaRegistro, ahora)
                });
                Registrar(dto, idGira, EventoBitacoraLogistica.GastoRegistrado, usuario, ahora,
                    $"{texto}, ${dto.monto.Value.ToString("N2", CultureInfo.InvariantCulture)}");
            }, ct);

        public Task<GiraMotoristaDto> ReportarIncidenciaAsync(int idGira, AddIncidenciaGiraDto dto, string usuario, CancellationToken ct) =>
            EjecutarAsync(idGira, null, EventoBitacoraLogistica.IncidenciaRegistrada, dto, usuario, async gira =>
            {
                if (gira.idEstado != EstadoGira.Asignada && gira.idEstado != EstadoGira.EnRuta)
                    throw new LogisticaConflictoException("Solo se reportan incidencias en una gira asignada o en ruta.");
                if (dto.idGiraGestion is int idParada) await ParadaAsync(idGira, idParada, ct);
                var tipo = await _context.tipoIncidenciaLogistica.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.idTipoIncidencia == dto.idTipoIncidencia, ct)
                    ?? throw new LogisticaReglaException("El tipo de incidencia no existe.");
                var descripcion = Limpio(dto.descripcion);
                if (tipo.idTipoIncidencia == TipoIncidencia.Otro && descripcion is null)
                    throw new LogisticaReglaException("Describe la incidencia.");

                var ahora = DateTime.Now;
                var incidencia = new incidenciaGira
                {
                    idGira = idGira,
                    idGiraGestion = dto.idGiraGestion,
                    idTipoIncidencia = tipo.idTipoIncidencia,
                    descripcion = descripcion,
                    idEstado = EstadoIncidencia.Abierta,
                    tipoReporte = TipoReporteLogistica.Incidencia,
                    uuidDispositivo = dto.uuidDispositivo,
                    registradoPor = usuario,
                    fechaRegistro = Hora(dto, gira.fechaRegistro, ahora)
                };
                _context.incidenciaGira.Add(incidencia);
                await _context.SaveChangesAsync(ct); // da el idIncidencia de la bitácora
                Registrar(dto, idGira, EventoBitacoraLogistica.IncidenciaRegistrada, usuario, ahora,
                    descripcion is null ? tipo.nombre : $"{tipo.nombre}: {descripcion}",
                    idParada: dto.idGiraGestion, idIncidencia: incidencia.idIncidencia);
            }, ct);

        // ---------------------------------------------------------------- Regreso

        public async Task<GiraMotoristaDto> PasarPendientesAsync(int idGira, bool pasar, string usuario, CancellationToken ct)
        {
            await using (var tx = await _context.Database.BeginTransactionAsync(ct))
            {
                var gira = await GiraPropiaAsync(idGira, usuario, ct);
                ExigirEnRuta(gira);
                if (gira.pasarPendientes != pasar)
                {
                    gira.pasarPendientes = pasar;
                    Actualizada(gira, usuario, DateTime.Now);
                    await _context.SaveChangesAsync(ct);
                }
                await tx.CommitAsync(ct);
            }
            return await _giras.DetalleAsync(idGira, ct);
        }

        public Task<GiraMotoristaDto> CerrarAsync(int idGira, CierreGiraDto dto, IFormFile foto, string usuario, CancellationToken ct)
        {
            _anexos.Validar(TipoEntidadAnexo.GiraRuta, foto);
            return EjecutarAsync(idGira, null, EventoBitacoraLogistica.RetornoRegistrado, dto, usuario, async gira =>
            {
                ExigirEnRuta(gira);
                var paradas = await _context.giraGestion.AsNoTracking().Where(p => p.idGira == idGira)
                    .Select(p => new { p.idEstado, p.fechaResultado }).ToListAsync(ct);
                var abiertas = paradas.Count(p => p.idEstado != EstadoParada.Realizada && p.idEstado != EstadoParada.NoRealizada);
                if (abiertas > 0)
                    throw new LogisticaConflictoException(abiertas == 1 ? "Falta cerrar 1 parada." : $"Faltan {abiertas} paradas por cerrar.");
                if (dto.kmFinal < gira.kmInicial)
                    throw new LogisticaReglaException($"El kilometraje final es menor que el de arranque ({Numero(gira.kmInicial.Value)} km).");
                await ExigirQueQuepaAsync(gira.idVehiculo, dto.galonesRetorno, ct);

                if (dto.pasarPendientes is bool pasar && pasar != gira.pasarPendientes)
                {
                    if (!await _permisos.TienePermisoEspecificoAsync(usuario, SubModuloLogistica.RutaMotorista, PermisoLogistica.PasarSiguienteGira, ct))
                        throw new LogisticaProhibidoException("No tienes permiso para cambiar qué pasa con las gestiones no realizadas.");
                    gira.pasarPendientes = pasar;
                }

                var ahora = DateTime.Now;
                var ultimoPaso = paradas.Max(p => p.fechaResultado) ?? gira.fechaSalidaReal ?? gira.fechaRegistro;
                gira.fechaRetornoReal = Hora(dto, ultimoPaso, ahora);
                gira.kmFinal = dto.kmFinal;
                gira.galonesRetorno = dto.galonesRetorno ?? 0m;
                gira.montoCombustibleRetorno = dto.montoCombustibleRetorno ?? 0m;
                gira.nivelCombustibleRetorno = dto.nivelCombustibleRetorno;
                gira.idEstado = EstadoGira.PendienteLiquidacion;
                Actualizada(gira, usuario, ahora);

                var devueltas = gira.pasarPendientes ? await DevolverNoRealizadasAsync(idGira, usuario, ahora, ct) : 0;
                Registrar(dto, idGira, EventoBitacoraLogistica.RetornoRegistrado, usuario, ahora,
                    $"{Numero(dto.kmFinal!.Value)} km" + (devueltas == 0 ? "" : devueltas == 1
                        ? "; 1 gestión volvió a pendientes" : $"; {devueltas} gestiones volvieron a pendientes"),
                    EstadoGira.EnRuta, EstadoGira.PendienteLiquidacion);
                await _anexos.GuardarAsync(TipoEntidadAnexo.GiraRuta, idGira, foto, usuario, "Tablero en el retorno", ct);
            }, ct);
        }

        /// <summary>
        /// No realizada → Pendiente, para que el coordinador las asigne. Omite las que ya se reintentaron y pasaron
        /// por otra gira. La parada conserva su resultado como historial.
        /// </summary>
        private async Task<int> DevolverNoRealizadasAsync(int idGira, string usuario, DateTime ahora, CancellationToken ct)
        {
            var gestiones = await _context.giraGestion
                .Where(p => p.idGira == idGira && p.idEstado == EstadoParada.NoRealizada
                            && p.idGestionNavigation.idEstado == EstadoGestion.NoRealizada
                            && !p.idGestionNavigation.giraGestion.Any(o => o.idGiraGestion > p.idGiraGestion))
                .Select(p => p.idGestionNavigation)
                .ToListAsync(ct);
            foreach (var g in gestiones)
            {
                g.idEstado = EstadoGestion.Pendiente;
                Actualizada(g, usuario, ahora);
                RegistrarGestion(g.idGestion, idGira, EventoBitacoraLogistica.GestionReintentada, "Volvió a pendientes al cerrar la gira",
                    EstadoGestion.NoRealizada, EstadoGestion.Pendiente, usuario, ahora);
            }
            return gestiones.Count;
        }

        // ---------------------------------------------------------------- Apoyo

        /// <summary>
        /// Transacción, bloqueo de la gira, dueño y reintentos: si el uuid ya se guardó para lo mismo, no repite la
        /// acción y responde igual que la primera vez.
        /// </summary>
        private async Task<GiraMotoristaDto> EjecutarAsync(int idGira, int? idParada, int idTipoEvento, RegistroDispositivoDto dto,
            string usuario, Func<giraRuta, Task> accion, CancellationToken ct)
        {
            try
            {
                await using var tx = await _context.Database.BeginTransactionAsync(ct);
                var gira = await GiraPropiaAsync(idGira, usuario, ct);
                var previo = await _context.bitacoraGira.AsNoTracking()
                    .Where(b => b.uuidDispositivo == dto.uuidDispositivo)
                    .Select(b => new { b.idGira, b.idGiraGestion, b.idTipoEvento })
                    .FirstOrDefaultAsync(ct);

                if (previo is null)
                {
                    await accion(gira);
                    await _context.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);
                }
                else if (previo.idGira != idGira || previo.idTipoEvento != idTipoEvento
                         || (idParada.HasValue && previo.idGiraGestion != idParada))
                    throw new LogisticaConflictoException("Ese identificador ya se usó en otro registro.");
            }
            catch
            {
                _anexos.DescartarArchivos(); // la transacción se revirtió: no dejar archivos sin fila
                throw;
            }
            return await _giras.DetalleAsync(idGira, ct);
        }

        private async Task<giraRuta> GiraPropiaAsync(int idGira, string usuario, CancellationToken ct)
        {
            var gira = await _context.BloquearGiraAsync(idGira, ct);
            return string.Equals(gira.motorista, usuario, StringComparison.OrdinalIgnoreCase)
                ? gira
                : throw new LogisticaProhibidoException("Esta gira está asignada a otro motorista.");
        }

        private async Task<giraGestion> ParadaAsync(int idGira, int idParada, CancellationToken ct) =>
            await _context.giraGestion
                .Include(p => p.idGestionNavigation).ThenInclude(g => g.idTipoGestionNavigation)
                .FirstOrDefaultAsync(p => p.idGiraGestion == idParada && p.idGira == idGira, ct)
            ?? throw new LogisticaNoEncontradoException("La parada no existe en esta gira.");

        private static void ExigirEstado(giraRuta gira, int estado, string mensaje)
        {
            if (gira.idEstado != estado) throw new LogisticaConflictoException(mensaje);
        }

        private static void ExigirEnRuta(giraRuta gira) =>
            ExigirEstado(gira, EstadoGira.EnRuta, "La gira no está en ruta.");

        private async Task ExigirQueQuepaAsync(int idVehiculo, decimal? galones, CancellationToken ct)
        {
            var capacidad = await _context.vehiculo.Where(v => v.idVehiculo == idVehiculo).Select(v => v.capacidadTanqueGal).FirstAsync(ct);
            if (galones > capacidad)
                throw new LogisticaReglaException($"Los galones no pueden pasar de {capacidad.Value.ToString("0.##", CultureInfo.InvariantCulture)}, la capacidad del tanque.");
        }

        /// <summary>Hora del hecho: la del teléfono si es posible (ni futura ni anterior al paso previo); si no, la del servidor.</summary>
        private static DateTime Hora(RegistroDispositivoDto dto, DateTime pasoPrevio, DateTime ahora) =>
            Local(dto.fechaDispositivo) is DateTime f && f <= ahora && f >= pasoPrevio ? f : ahora;

        private static DateTime? Local(DateTime? fecha)
        {
            if (fecha is not DateTime f) return null;
            f = f.Kind == DateTimeKind.Utc ? f.ToLocalTime() : f;
            return f.Year >= 2000 && f.Year < 9000 ? f : null; // reloj sin configurar: cabe en datetime
        }

        private void Registrar(RegistroDispositivoDto dto, int idGira, int idTipoEvento, string usuario, DateTime ahora, string comentario,
            int? anterior = null, int? nuevo = null, int? idParada = null, int? idIncidencia = null) =>
            _context.bitacoraGira.Add(new bitacoraGira
            {
                idGira = idGira,
                idGiraGestion = idParada,
                idIncidencia = idIncidencia,
                idTipoEvento = idTipoEvento,
                comentario = comentario,
                estadoAnterior = anterior,
                estadoNuevo = nuevo,
                uuidDispositivo = dto.uuidDispositivo,
                fechaDispositivo = Local(dto.fechaDispositivo),
                usuario = usuario,
                fecha = ahora
            });

        private void RegistrarGestion(int idGestion, int idGira, int idTipoEvento, string comentario, int? anterior, int nuevo,
            string usuario, DateTime ahora) =>
            _context.bitacoraGestion.Add(new bitacoraGestion
            {
                idGestion = idGestion,
                idGira = idGira,
                idTipoEvento = idTipoEvento,
                comentario = comentario,
                estadoAnterior = anterior,
                estadoNuevo = nuevo,
                usuario = usuario,
                fecha = ahora
            });

        private static void Actualizada(giraRuta g, string usuario, DateTime ahora) => (g.actualizadoPor, g.fechaActualizacion) = (usuario, ahora);
        private static void Actualizada(giraGestion p, string usuario, DateTime ahora) => (p.actualizadoPor, p.fechaActualizacion) = (usuario, ahora);
        private static void Actualizada(gestionLogistica g, string usuario, DateTime ahora) => (g.actualizadoPor, g.fechaActualizacion) = (usuario, ahora);

        private static string Codigo(gestionLogistica g) => g.idTipoGestionNavigation.prefijo + g.idGestion;
        private static string Numero(int valor) => valor.ToString("N0", CultureInfo.InvariantCulture);
        private static string? Limpio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
    }
}
