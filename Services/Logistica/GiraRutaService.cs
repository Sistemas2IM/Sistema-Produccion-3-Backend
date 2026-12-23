using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Models;
using Sistema_Produccion_3_Backend.Services.Permisos;
using Sistema_Produccion_3_Backend.Validators.Logistica;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public class GiraRutaService : IGiraRutaService
    {
        private readonly base_nuevaContext _context;
        private readonly IGestionLogisticaService _gestiones;
        private readonly IPermisoService _permisos;

        public GiraRutaService(base_nuevaContext context, IGestionLogisticaService gestiones, IPermisoService permisos)
        {
            _context = context;
            _gestiones = gestiones;
            _permisos = permisos;
        }

        // ---------------------------------------------------------------- Lectura

        public async Task<List<GiraRutaListaDto>> ListarAsync(FiltroGirasDto filtro, CancellationToken ct)
        {
            var q = _context.giraRuta.AsNoTracking().Where(g => !g.archivado);
            if (filtro.desde.HasValue) q = q.Where(g => g.fechaGira >= filtro.desde);
            if (filtro.hasta.HasValue) q = q.Where(g => g.fechaGira <= filtro.hasta);
            if (filtro.idEstado.HasValue) q = q.Where(g => g.idEstado == filtro.idEstado);
            if (!string.IsNullOrWhiteSpace(filtro.motorista))
            {
                var motorista = filtro.motorista.Trim();
                q = q.Where(g => g.motorista == motorista);
            }

            var giras = await q.OrderByDescending(g => g.fechaGira).ThenByDescending(g => g.idGira)
                .Select(Proyeccion<GiraRutaListaDto>())
                .ToListAsync(ct);
            await CargarTotalesAsync(q, giras, ct);
            return giras;
        }

        public async Task<GiraRutaDto?> ObtenerAsync(int idGira, string usuario, CancellationToken ct)
        {
            var dto = await CargarDetalleAsync<GiraRutaDto>(idGira, ct);
            if (dto is not null &&
                await _permisos.TienePermisoEspecificoAsync(usuario, SubModuloLogistica.GirasRuta, PermisoLogistica.VerLogs, ct))
                dto.bitacora = await EventosAsync(idGira, ct);
            return dto;
        }

        public async Task<T?> CargarDetalleAsync<T>(int idGira, CancellationToken ct) where T : GiraRutaDto, new()
        {
            var q = _context.giraRuta.AsNoTracking().Where(g => g.idGira == idGira);
            var dto = await q.Select(Proyeccion<T>()).FirstOrDefaultAsync(ct);
            if (dto is null) return null;

            await CargarTotalesAsync(q, new List<T> { dto }, ct);

            dto.paradas = await _context.giraGestion.AsNoTracking()
                .Where(p => p.idGira == idGira)
                .OrderBy(p => p.orden).ThenBy(p => p.idGiraGestion)
                .Select(p => new ParadaGiraDto
                {
                    idGiraGestion = p.idGiraGestion,
                    idGira = p.idGira,
                    idGestion = p.idGestion,
                    orden = p.orden,
                    idEstado = p.idEstado,
                    nombreEstado = p.idEstadoNavigation.nombreEstado,
                    tipoReporte = p.tipoReporte,
                    cargada = p.cargada,
                    documentoFaltante = p.documentoFaltante,
                    fechaLlegada = p.fechaLlegada,
                    latitudLlegada = p.latitudLlegada,
                    longitudLlegada = p.longitudLlegada,
                    distanciaMetros = p.distanciaMetros,
                    documentoVerificado = p.documentoVerificado,
                    nombreReceptor = p.nombreReceptor,
                    idMotivoNoRealizada = p.idMotivoNoRealizada,
                    nombreMotivoNoRealizada = p.idMotivoNoRealizadaNavigation.nombre,
                    entregaParcial = p.entregaParcial,
                    formaCobro = p.formaCobro,
                    montoCobrado = p.montoCobrado,
                    montoPagado = p.montoPagado,
                    numeroDocumentoValor = p.numeroDocumentoValor,
                    fechaPagoQuedan = p.fechaPagoQuedan,
                    fechaResultado = p.fechaResultado,
                    comentarioResultado = p.comentarioResultado,
                    registradoPor = p.registradoPor,
                    fechaRegistro = p.fechaRegistro,
                    actualizadoPor = p.actualizadoPor,
                    fechaActualizacion = p.fechaActualizacion
                })
                .ToListAsync(ct);
            var gestiones = (await _gestiones.ListarDeGiraAsync(idGira, ct)).ToDictionary(g => g.idGestion);
            foreach (var p in dto.paradas)
            {
                p.gestion = gestiones.GetValueOrDefault(p.idGestion);
                p.codigoGestion = p.gestion?.codigo ?? "";
            }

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

            dto.gastos = await _context.gastoGira.AsNoTracking()
                .Where(g => g.idGira == idGira)
                .OrderBy(g => g.idGasto)
                .Select(g => new GastoGiraDto
                {
                    idGasto = g.idGasto,
                    idGira = g.idGira,
                    concepto = g.concepto,
                    monto = g.monto,
                    registradoPor = g.registradoPor,
                    fechaRegistro = g.fechaRegistro
                })
                .ToListAsync(ct);

            dto.liquidacion = await _context.liquidacionGira.AsNoTracking()
                .Where(l => l.idGira == idGira)
                .Select(l => new LiquidacionGiraDto
                {
                    idGira = l.idGira,
                    efectivoRecibido = l.efectivoRecibido,
                    chequesRecibidos = l.chequesRecibidos,
                    quedanRecibidos = l.quedanRecibidos,
                    valoresRecibidos = l.valoresRecibidos,
                    recibidoPor = l.recibidoPor,
                    fechaRecepcion = l.fechaRecepcion,
                    revisadoPor = l.revisadoPor,
                    fechaRevision = l.fechaRevision,
                    autorizadoPor = l.autorizadoPor,
                    fechaAutorizacion = l.fechaAutorizacion,
                    comentario = l.comentario,
                    registradoPor = l.registradoPor,
                    fechaRegistro = l.fechaRegistro,
                    actualizadoPor = l.actualizadoPor,
                    fechaActualizacion = l.fechaActualizacion
                })
                .FirstOrDefaultAsync(ct);

            dto.cantidadIncidencias = await _context.incidenciaGira
                .CountAsync(i => i.idGira == idGira && !i.cancelado, ct);

            return dto;
        }

        public async Task<List<BitacoraGiraDto>> ListarBitacoraAsync(int idGira, CancellationToken ct)
        {
            if (!await _context.giraRuta.AnyAsync(g => g.idGira == idGira, ct)) throw NoExiste();
            return await EventosAsync(idGira, ct);
        }

        private Task<List<BitacoraGiraDto>> EventosAsync(int idGira, CancellationToken ct) =>
            _context.bitacoraGira.Where(b => b.idGira == idGira).ListarEventosAsync(ct);

        private static Expression<Func<giraRuta, T>> Proyeccion<T>() where T : GiraRutaListaDto, new() =>
            g => new T
            {
                idGira = g.idGira,
                codigo = g.idGira.ToString(),
                fechaGira = g.fechaGira,
                horaSalida = HoraLogistica.Formato(g.horaSalida),
                horaRetorno = g.horaRetorno == null ? null : HoraLogistica.Formato(g.horaRetorno.Value),
                motorista = g.motorista,
                nombreMotorista = ((g.motoristaNavigation.nombres ?? "") + " " + (g.motoristaNavigation.apellidos ?? "")).Trim(),
                idVehiculo = g.idVehiculo,
                codigoVehiculo = g.idVehiculoNavigation.codigo,
                capacidadKg = g.idVehiculoNavigation.capacidadKg,
                zona = g.zona,
                fondoCajaChica = g.fondoCajaChica,
                fechaCarga = g.fechaCarga,
                cargadoPor = g.cargadoPor,
                fechaArranque = g.fechaArranque,
                kmInicial = g.kmInicial,
                galonesSalida = g.galonesSalida,
                montoCombustibleSalida = g.montoCombustibleSalida,
                nivelCombustibleSalida = g.nivelCombustibleSalida,
                fechaSalidaReal = g.fechaSalidaReal,
                salidaAutorizadaPor = g.salidaAutorizadaPor,
                observacionDocumentos = g.observacionDocumentos,
                fechaRetornoReal = g.fechaRetornoReal,
                kmFinal = g.kmFinal,
                galonesRetorno = g.galonesRetorno,
                montoCombustibleRetorno = g.montoCombustibleRetorno,
                nivelCombustibleRetorno = g.nivelCombustibleRetorno,
                pasarPendientes = g.pasarPendientes,
                idEstado = g.idEstado,
                nombreEstado = g.idEstadoNavigation.nombreEstado,
                tipoReporte = g.tipoReporte,
                registradoPor = g.registradoPor,
                fechaRegistro = g.fechaRegistro,
                actualizadoPor = g.actualizadoPor,
                fechaActualizacion = g.fechaActualizacion,
                cancelado = g.cancelado,
                archivado = g.archivado
            };

        /// <summary>Cantidad, carga, monto por cobrar y diferencias de cobro, con una sola consulta para todas las giras de la lista.</summary>
        private static async Task CargarTotalesAsync<T>(IQueryable<giraRuta> consulta, List<T> giras, CancellationToken ct)
            where T : GiraRutaListaDto
        {
            if (giras.Count == 0) return;
            var filas = await consulta.SelectMany(g => g.giraGestion)
                .Select(p => new
                {
                    p.idGira,
                    p.idEstado,
                    p.formaCobro,
                    p.montoCobrado,
                    p.idGestionNavigation.idTipoGestion,
                    p.idGestionNavigation.modalidadPago,
                    p.idGestionNavigation.pesoKg,
                    p.idGestionNavigation.montoCobrar,
                    p.idGestionNavigation.montoDocumento
                })
                .ToListAsync(ct);

            var porGira = filas.ToLookup(f => f.idGira);
            foreach (var gira in giras)
            {
                var suyas = porGira[gira.idGira];
                gira.cantidadGestiones = suyas.Count();
                gira.cargaKg = suyas.Sum(f => f.pesoKg ?? 0m);
                foreach (var f in suyas)
                {
                    var porCobrar = ReglasGira.PorCobrar(f.idTipoGestion, f.modalidadPago, f.montoCobrar, f.montoDocumento);
                    gira.porCobrar += porCobrar;
                    if (ReglasLiquidacion.HayDiferencia(f.idEstado, porCobrar, f.formaCobro, f.montoCobrado)) gira.cantidadDiferencias++;
                }
            }
        }

        // ---------------------------------------------------------------- Escritura

        public async Task<int> CrearAsync(AddGiraRutaDto dto, string usuario, CancellationToken ct)
        {
            var ids = dto.idsGestion ?? new List<int>();
            await ExigirPuedeCrearAsync(ids, usuario, ct);

            var ahora = DateTime.Now;
            var gira = new giraRuta
            {
                idEstado = EstadoGira.Borrador,
                tipoReporte = TipoReporteLogistica.Gira,
                pasarPendientes = true, // mismo valor por defecto que la base
                registradoPor = usuario,
                fechaRegistro = ahora
            };
            await AplicarCabeceraAsync(gira, dto, ct);

            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            _context.giraRuta.Add(gira);
            await _context.SaveChangesAsync(ct);

            Registrar(gira.idGira, EventoBitacoraLogistica.Creacion, usuario, ahora, "Gira creada en Borrador",
                nuevo: EstadoGira.Borrador);

            await AgregarGestionesAsync(gira.idGira, ids, usuario, ahora, ct);
            for (var i = 0; i < ids.Count; i++)
                _context.giraGestion.Add(NuevaParada(gira.idGira, ids[i], i + 1, usuario, ahora));

            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return gira.idGira;
        }

        public async Task ActualizarAsync(int idGira, UpdateGiraRutaDto dto, string usuario, CancellationToken ct)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            var gira = await _context.BloquearGiraAsync(idGira, ct);
            ExigirEditable(gira);

            var ahora = DateTime.Now;
            var anterior = Programacion(gira);
            var vehiculo = gira.idVehiculo;
            await AplicarCabeceraAsync(gira, dto, ct);
            if (gira.idVehiculo != vehiculo) await ReiniciarSalidaAsync(gira, conArranque: true, ct);
            Actualizada(gira, usuario, ahora);

            var nueva = Programacion(gira);
            if (anterior != nueva)
                Registrar(idGira, EventoBitacoraLogistica.Reprogramacion, usuario, ahora, $"Reprogramada: {anterior} → {nueva}");

            await _context.SaveChangesAsync(ct);
            await RevalidarSiAsignadaAsync(gira, ct);
            await tx.CommitAsync(ct);
        }

        public async Task ActualizarParadasAsync(int idGira, List<int> idsGestion, string usuario, CancellationToken ct)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            var gira = await _context.BloquearGiraAsync(idGira, ct);
            ExigirEditable(gira);

            var ahora = DateTime.Now;
            var actuales = await _context.giraGestion.Where(p => p.idGira == idGira).ToDictionaryAsync(p => p.idGestion, ct);
            var quitadas = actuales.Keys.Except(idsGestion).ToList();
            var agregadas = idsGestion.Where(id => !actuales.ContainsKey(id)).ToList();

            if (quitadas.Count > 0)
            {
                _context.giraGestion.RemoveRange(quitadas.Select(id => actuales[id]));
                await LiberarGestionesAsync(idGira, quitadas, "Se quitó de la gira", usuario, ahora, ct);
                var codigos = await CodigosAsync(quitadas, ct);
                Registrar(idGira, EventoBitacoraLogistica.GestionQuitada, usuario, ahora, $"Se quitaron {Unir(codigos)}");
            }

            if (agregadas.Count > 0) await ReiniciarSalidaAsync(gira, conArranque: false, ct);
            await AgregarGestionesAsync(idGira, agregadas, usuario, ahora, ct);
            for (var i = 0; i < idsGestion.Count; i++)
            {
                if (!actuales.TryGetValue(idsGestion[i], out var parada))
                    _context.giraGestion.Add(NuevaParada(idGira, idsGestion[i], i + 1, usuario, ahora));
                else if (parada.orden != i + 1)
                {
                    parada.orden = (short)(i + 1);
                    parada.actualizadoPor = usuario;
                    parada.fechaActualizacion = ahora;
                }
            }

            Actualizada(gira, usuario, ahora);
            await _context.SaveChangesAsync(ct);
            await RevalidarSiAsignadaAsync(gira, ct);
            await tx.CommitAsync(ct);
        }

        public async Task<List<string>> ConfirmarAsync(int idGira, string usuario, CancellationToken ct)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            var gira = await _context.BloquearGiraAsync(idGira, ct);
            if (gira.idEstado != EstadoGira.Borrador)
                throw new LogisticaConflictoException("Solo se puede confirmar una gira en Borrador.");

            var (resultado, duracion) = await ValidarAsync(gira, ct);
            if (resultado.Bloqueos.Count > 0)
                throw new LogisticaBloqueosException("La gira tiene bloqueos y no se puede confirmar.", resultado.Bloqueos);

            var avisos = resultado.Avisos;
            avisos.AddRange(await AvisosDeCruceAsync(gira, duracion, ct));

            var ahora = DateTime.Now;
            gira.idEstado = EstadoGira.Asignada;
            Actualizada(gira, usuario, ahora);
            Registrar(idGira, EventoBitacoraLogistica.CambioEstado, usuario, ahora, "Borrador → Asignada",
                EstadoGira.Borrador, EstadoGira.Asignada);

            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return avisos;
        }

        public async Task CancelarAsync(int idGira, CancelarGiraDto dto, string usuario, CancellationToken ct)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            var gira = await _context.BloquearGiraAsync(idGira, ct);
            if (gira.idEstado == EstadoGira.Cancelada) throw new LogisticaConflictoException("La gira ya está cancelada.");
            ExigirEditable(gira);

            var ahora = DateTime.Now;
            var anterior = gira.idEstado;
            var motivo = dto.motivo!.Trim();

            // Las paradas se conservan como historial; las gestiones quedan libres para otra gira.
            var ids = await _context.giraGestion.Where(p => p.idGira == idGira).Select(p => p.idGestion).ToListAsync(ct);
            await LiberarGestionesAsync(idGira, ids, $"Gira cancelada: {motivo}", usuario, ahora, ct);

            gira.idEstado = EstadoGira.Cancelada;
            gira.cancelado = true;
            Actualizada(gira, usuario, ahora);
            var nombreAnterior = anterior == EstadoGira.Borrador ? "Borrador" : "Asignada";
            Registrar(idGira, EventoBitacoraLogistica.CambioEstado, usuario, ahora, $"{nombreAnterior} → Cancelada: {motivo}",
                anterior, EstadoGira.Cancelada);

            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }

        // ---------------------------------------------------------------- Reglas

        /// <summary>
        /// Con Agregar en Giras de ruta se crea cualquier gira. Con Agregar y planificar en Traslados, solo giras
        /// formadas por traslados entre bodegas.
        /// </summary>
        private async Task ExigirPuedeCrearAsync(List<int> idsGestion, string usuario, CancellationToken ct)
        {
            if (await _permisos.TieneAccesoAsync(usuario, SubModuloLogistica.GirasRuta, AccionPermiso.Agregar, ct)) return;
            if (!await _permisos.TieneAccesoAsync(usuario, SubModuloLogistica.Traslados, AccionPermiso.Agregar, ct)
                || !await _permisos.TienePermisoEspecificoAsync(usuario, SubModuloLogistica.Traslados, PermisoLogistica.Planificar, ct))
                throw new LogisticaProhibidoException("No tienes permiso para esta acción.");
            if (idsGestion.Count == 0 || await _context.gestionLogistica.AnyAsync(g =>
                    idsGestion.Contains(g.idGestion) && g.idTipoGestion != TipoGestion.Traslado, ct))
                throw new LogisticaProhibidoException("Desde Traslados solo puedes crear giras con traslados entre bodegas.");
        }

        private async Task RevalidarSiAsignadaAsync(giraRuta gira, CancellationToken ct)
        {
            if (gira.idEstado != EstadoGira.Asignada) return;
            var (resultado, _) = await ValidarAsync(gira, ct);
            if (resultado.Bloqueos.Count > 0) // sin commit: la transacción se revierte
                throw new LogisticaBloqueosException("La gira ya está asignada y el cambio tiene bloqueos.", resultado.Bloqueos);
        }

        /// <summary>Valida con lo que ya está guardado en la transacción.</summary>
        private async Task<(ResultadoGira resultado, int duracion)> ValidarAsync(giraRuta gira, CancellationToken ct) =>
            await _context.ValidarGiraAsync(gira, await _gestiones.ListarDeGiraAsync(gira.idGira, ct), ct);

        /// <summary>Otras giras ya confirmadas del mismo día que usan al motorista o el vehículo a la misma hora.</summary>
        private async Task<List<string>> AvisosDeCruceAsync(giraRuta gira, int duracion, CancellationToken ct)
        {
            var otras = await _context.giraRuta.AsNoTracking()
                .Where(g => g.fechaGira == gira.fechaGira && g.idGira != gira.idGira
                            && g.idEstado != EstadoGira.Borrador && g.idEstado != EstadoGira.Cancelada
                            && (g.motorista == gira.motorista || g.idVehiculo == gira.idVehiculo))
                .OrderBy(g => g.idGira)
                .Select(g => new
                {
                    g.idGira, g.horaSalida, g.horaRetorno,
                    mismoMotorista = g.motorista == gira.motorista,
                    mismoVehiculo = g.idVehiculo == gira.idVehiculo
                })
                .ToListAsync(ct);

            var propia = ReglasGira.Intervalo(gira.horaSalida, gira.horaRetorno, duracion);
            return otras
                .Select(o => (o, horas: ReglasGira.Intervalo(o.horaSalida, o.horaRetorno, duracion)))
                .Where(x => ReglasGira.SeCruzan(propia, x.horas))
                .Select(x =>
                {
                    var quien = x.o.mismoMotorista && x.o.mismoVehiculo ? "El motorista y el vehículo ya están"
                        : x.o.mismoMotorista ? "El motorista ya está"
                        : "El vehículo ya está";
                    return $"{quien} en la gira {x.o.idGira} ese día, de {ReglasGira.Hora(x.horas.inicio)} a {ReglasGira.Hora(x.horas.fin)}.";
                })
                .ToList();
        }

        /// <summary>
        /// El motorista ya había revisado la carga y el cambio la deja incompleta: debe confirmarla otra vez.
        /// Con otro vehículo, también el arranque, porque el kilometraje es del anterior.
        /// </summary>
        private async Task ReiniciarSalidaAsync(giraRuta gira, bool conArranque, CancellationToken ct)
        {
            if (gira.fechaCarga is null && gira.fechaArranque is null) return;
            gira.fechaCarga = null;
            gira.cargadoPor = null;
            foreach (var p in await _context.giraGestion.Where(p => p.idGira == gira.idGira && p.cargada).ToListAsync(ct))
                p.cargada = false;
            if (!conArranque) return;
            gira.fechaArranque = null;
            gira.kmInicial = null;
            gira.galonesSalida = null;
            gira.montoCombustibleSalida = null;
            gira.nivelCombustibleSalida = null;
        }

        private static void ExigirEditable(giraRuta gira)
        {
            if (gira.idEstado != EstadoGira.Borrador && gira.idEstado != EstadoGira.Asignada)
                throw new LogisticaConflictoException("Solo se puede modificar una gira en Borrador o Asignada.");
        }

        /// <summary>
        /// Copia los datos editables. El vehículo y el motorista solo se validan si cambian: una gira que ya los
        /// tenía se puede seguir editando aunque se hayan desactivado después.
        /// </summary>
        private async Task AplicarCabeceraAsync(giraRuta gira, GuardarGiraRutaDto dto, CancellationToken ct)
        {
            var motorista = dto.motorista!.Trim();
            if (!string.Equals(gira.motorista, motorista, StringComparison.OrdinalIgnoreCase))
            {
                // Mismo criterio que el catálogo de motoristas: activo y con acceso a Ruta del motorista (57).
                gira.motorista = await _context.usuario
                    .Where(u => u.user == motorista && u.status == true && _context.permiso.Any(p =>
                        p.idRol == u.idRol && p.idSubModulo == SubModuloLogistica.RutaMotorista && p.canRead == true))
                    .Select(u => u.user)
                    .FirstOrDefaultAsync(ct)
                    ?? throw new LogisticaReglaException("El motorista no existe, está inactivo o no tiene acceso a la ruta del motorista.");
            }

            if (gira.idVehiculo != dto.idVehiculo)
            {
                if (!await _context.vehiculo.AnyAsync(v => v.idVehiculo == dto.idVehiculo && v.activo, ct))
                    throw new LogisticaReglaException("El vehículo no existe o está inactivo.");
                gira.idVehiculo = dto.idVehiculo;
            }

            HoraLogistica.TryParse(dto.horaSalida, out var salida); // ya validada
            gira.fechaGira = dto.fechaGira!.Value;
            gira.horaSalida = salida;
            gira.horaRetorno = HoraLogistica.TryParse(dto.horaRetorno, out var retorno) ? retorno : null;
            gira.zona = string.IsNullOrWhiteSpace(dto.zona) ? null : dto.zona.Trim();
            gira.fondoCajaChica = dto.fondoCajaChica ?? 0m;
        }

        // ---------------------------------------------------------------- Gestiones de la gira

        /// <summary>
        /// Pendiente → Asignada, con sus eventos. El UPDATE condicionado evita que dos personas tomen la misma
        /// gestión a la vez. Se llama dentro de la transacción.
        /// </summary>
        private async Task AgregarGestionesAsync(int idGira, List<int> ids, string usuario, DateTime ahora, CancellationToken ct)
        {
            if (ids.Count == 0) return;

            var libres = _context.gestionLogistica.Where(g => ids.Contains(g.idGestion)
                && g.idEstado == EstadoGestion.Pendiente && g.modalidadSalida == ValoresGestion.SalidaGira
                && !g.cancelado && !g.archivado);

            // Se identifican antes del UPDATE para poder nombrar la que falta.
            var idsLibres = await libres.Select(g => g.idGestion).ToListAsync(ct);
            var ocupadas = ids.Except(idsLibres).ToList();
            if (ocupadas.Count > 0)
            {
                var codigos = await CodigosAsync(ocupadas, ct);
                if (codigos.Count < ocupadas.Count) throw new LogisticaReglaException("Alguna de las gestiones no existe.");
                throw new LogisticaConflictoException(codigos.Count == 1
                    ? $"La gestión {codigos[0]} ya no está pendiente."
                    : $"Las gestiones {Unir(codigos)} ya no están pendientes.");
            }

            var tomadas = await libres.ExecuteUpdateAsync(s => s
                .SetProperty(g => g.idEstado, EstadoGestion.Asignada)
                .SetProperty(g => g.actualizadoPor, usuario)
                .SetProperty(g => g.fechaActualizacion, ahora), ct);
            if (tomadas != ids.Count)
                throw new LogisticaConflictoException("Otra persona acaba de tomar una de las gestiones. Actualiza la lista e intenta de nuevo.");

            foreach (var id in ids)
                RegistrarGestion(id, idGira, EventoBitacoraLogistica.GestionAgregada, "Se agregó a la gira",
                    EstadoGestion.Pendiente, EstadoGestion.Asignada, usuario, ahora);
            Registrar(idGira, EventoBitacoraLogistica.GestionAgregada, usuario, ahora,
                $"Se agregaron {Unir(await CodigosAsync(ids, ct))}");
        }

        /// <summary>Asignada → Pendiente, con su evento en la bitácora de cada gestión.</summary>
        private async Task LiberarGestionesAsync(int idGira, List<int> ids, string comentario, string usuario, DateTime ahora,
            CancellationToken ct)
        {
            if (ids.Count == 0) return;
            await _context.gestionLogistica
                .Where(g => ids.Contains(g.idGestion) && g.idEstado == EstadoGestion.Asignada)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(g => g.idEstado, EstadoGestion.Pendiente)
                    .SetProperty(g => g.actualizadoPor, usuario)
                    .SetProperty(g => g.fechaActualizacion, ahora), ct);

            foreach (var id in ids)
                RegistrarGestion(id, idGira, EventoBitacoraLogistica.GestionQuitada, comentario,
                    EstadoGestion.Asignada, EstadoGestion.Pendiente, usuario, ahora);
        }

        /// <summary>Códigos (DSP-15) en el mismo orden de los ids. Omite los que no existen.</summary>
        private async Task<List<string>> CodigosAsync(List<int> ids, CancellationToken ct)
        {
            var codigos = await _context.gestionLogistica.AsNoTracking()
                .Where(g => ids.Contains(g.idGestion))
                .Select(g => new { g.idGestion, codigo = g.idTipoGestionNavigation.prefijo + g.idGestion.ToString() })
                .ToDictionaryAsync(g => g.idGestion, g => g.codigo, ct);
            return ids.Where(codigos.ContainsKey).Select(id => codigos[id]).ToList();
        }

        private static giraGestion NuevaParada(int idGira, int idGestion, int orden, string usuario, DateTime ahora) => new()
        {
            idGira = idGira,
            idGestion = idGestion,
            orden = (short)orden,
            idEstado = EstadoParada.Programada,
            tipoReporte = TipoReporteLogistica.Parada,
            registradoPor = usuario,
            fechaRegistro = ahora
        };

        // ---------------------------------------------------------------- Apoyo

        private void Registrar(int idGira, int idTipoEvento, string usuario, DateTime fecha, string comentario,
            int? anterior = null, int? nuevo = null) =>
            _context.bitacoraGira.Add(new bitacoraGira
            {
                idGira = idGira,
                idTipoEvento = idTipoEvento,
                comentario = comentario,
                estadoAnterior = anterior,
                estadoNuevo = nuevo,
                usuario = usuario,
                fecha = fecha
            });

        private void RegistrarGestion(int idGestion, int idGira, int idTipoEvento, string comentario,
            int anterior, int nuevo, string usuario, DateTime fecha) =>
            _context.bitacoraGestion.Add(new bitacoraGestion
            {
                idGestion = idGestion,
                idGira = idGira,
                idTipoEvento = idTipoEvento,
                comentario = comentario,
                estadoAnterior = anterior,
                estadoNuevo = nuevo,
                usuario = usuario,
                fecha = fecha
            });

        private static void Actualizada(giraRuta gira, string usuario, DateTime ahora)
        {
            gira.actualizadoPor = usuario;
            gira.fechaActualizacion = ahora;
        }

        private static string Programacion(giraRuta g) => $"{ReglasGira.Fecha(g.fechaGira)} {HoraLogistica.Formato(g.horaSalida)}";

        private static string Unir(List<string> textos) =>
            textos.Count > 1 ? $"{string.Join(", ", textos.Take(textos.Count - 1))} y {textos[^1]}" : textos.FirstOrDefault() ?? "";

        private static LogisticaNoEncontradoException NoExiste() => new("La gira no existe.");
    }
}
