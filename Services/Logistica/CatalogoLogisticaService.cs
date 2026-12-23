using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Logistica.Catalogo;
using Sistema_Produccion_3_Backend.Models;
using Sistema_Produccion_3_Backend.Validators.Logistica;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public class CatalogoLogisticaService : ICatalogoLogisticaService
    {
        // Nombres de {catalogo} en la ruta (iguales a las propiedades de CatalogosLogisticaDto).
        public const string ConceptosGasto = "conceptosGasto";
        public const string TiposIncidencia = "tiposIncidencia";
        public const string MotivosNoRealizada = "motivosNoRealizada";
        public const string Checklist = "checklist";
        public const string Subtipos = "subtipos";
        // Solo lectura en get/{catalogo}.
        public const string TiposGestion = "tiposGestion";
        public const string Vehiculos = "vehiculos";
        public const string Motoristas = "motoristas";
        public const string Restriccion = "restriccion";
        public const string Parametros = "parametros";

        private readonly base_nuevaContext _context;
        private readonly IMapper _mapper;

        public CatalogoLogisticaService(base_nuevaContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // ---------------------------------------------------------------- Lectura

        public async Task<CatalogosLogisticaDto> ObtenerAsync(bool incluirInactivos, CancellationToken ct)
        {
            var todos = incluirInactivos;

            // Consultas en secuencia: el DbContext no admite consultas en paralelo.
            return new CatalogosLogisticaDto
            {
                tiposGestion = await TiposGestionAsync(todos, ct),
                subtipos = await SubtiposAsync(todos, ct),
                conceptosGasto = await ConceptosGastoAsync(todos, ct),
                tiposIncidencia = await TiposIncidenciaAsync(todos, ct),
                motivosNoRealizada = await MotivosNoRealizadaAsync(todos, ct),
                checklist = await ChecklistAsync(todos, ct),
                vehiculos = await VehiculosAsync(todos, ct),
                motoristas = await ObtenerMotoristasAsync(ct),
                restriccion = await RestriccionAsync(todos, ct),
                parametros = await ParametrosAsync(ct),
                fechaConsulta = DateTime.Now
            };
        }

        public async Task<object> ObtenerCatalogoAsync(string catalogo, bool incluirInactivos, CancellationToken ct)
        {
            var todos = incluirInactivos;
            var nombre = catalogo?.Trim() ?? "";
            bool Es(string clave) => string.Equals(nombre, clave, StringComparison.OrdinalIgnoreCase);

            if (Es(TiposGestion)) return await TiposGestionAsync(todos, ct);
            if (Es(Subtipos)) return await SubtiposAsync(todos, ct);
            if (Es(ConceptosGasto)) return await ConceptosGastoAsync(todos, ct);
            if (Es(TiposIncidencia)) return await TiposIncidenciaAsync(todos, ct);
            if (Es(MotivosNoRealizada)) return await MotivosNoRealizadaAsync(todos, ct);
            if (Es(Checklist)) return await ChecklistAsync(todos, ct);
            if (Es(Vehiculos)) return await VehiculosAsync(todos, ct);
            if (Es(Motoristas)) return await ObtenerMotoristasAsync(ct);
            if (Es(Restriccion)) return await RestriccionAsync(todos, ct);
            if (Es(Parametros)) return await ParametrosAsync(ct);

            throw new LogisticaNoEncontradoException("El catálogo no existe.");
        }

        private Task<List<TipoGestionLogisticaDto>> TiposGestionAsync(bool todos, CancellationToken ct) =>
            _context.tipoGestionLogistica.AsNoTracking()
                .Where(x => todos || x.activo).OrderBy(x => x.idTipoGestion)
                .ProjectTo<TipoGestionLogisticaDto>(_mapper.ConfigurationProvider).ToListAsync(ct);

        private Task<List<SubtipoGestionLogisticaDto>> SubtiposAsync(bool todos, CancellationToken ct) =>
            _context.subtipoGestionLogistica.AsNoTracking()
                .Where(x => todos || x.activo).OrderBy(x => x.idTipoGestion).ThenBy(x => x.idSubtipo)
                .ProjectTo<SubtipoGestionLogisticaDto>(_mapper.ConfigurationProvider).ToListAsync(ct);

        private Task<List<ConceptoGastoDto>> ConceptosGastoAsync(bool todos, CancellationToken ct) =>
            _context.conceptoGasto.AsNoTracking()
                .Where(x => todos || x.activo).OrderBy(x => x.nombre)
                .ProjectTo<ConceptoGastoDto>(_mapper.ConfigurationProvider).ToListAsync(ct);

        private Task<List<TipoIncidenciaLogisticaDto>> TiposIncidenciaAsync(bool todos, CancellationToken ct) =>
            _context.tipoIncidenciaLogistica.AsNoTracking()
                .Where(x => todos || x.activo).OrderBy(x => x.idTipoIncidencia)
                .ProjectTo<TipoIncidenciaLogisticaDto>(_mapper.ConfigurationProvider).ToListAsync(ct);

        private Task<List<MotivoNoRealizadaDto>> MotivosNoRealizadaAsync(bool todos, CancellationToken ct) =>
            _context.motivoNoRealizada.AsNoTracking()
                .Where(x => todos || x.activo).OrderBy(x => x.idMotivo)
                .ProjectTo<MotivoNoRealizadaDto>(_mapper.ConfigurationProvider).ToListAsync(ct);

        private Task<List<ChecklistVehiculoDto>> ChecklistAsync(bool todos, CancellationToken ct) =>
            _context.checklistVehiculo.AsNoTracking()
                .Where(x => todos || x.activo).OrderBy(x => x.orden).ThenBy(x => x.idItem)
                .ProjectTo<ChecklistVehiculoDto>(_mapper.ConfigurationProvider).ToListAsync(ct);

        private Task<List<VehiculoCatalogoDto>> VehiculosAsync(bool todos, CancellationToken ct) =>
            _context.vehiculo.AsNoTracking()
                .Where(x => todos || x.activo).OrderBy(x => x.codigo)
                .ProjectTo<VehiculoCatalogoDto>(_mapper.ConfigurationProvider).ToListAsync(ct);

        private Task<List<ParametroLogisticaDto>> ParametrosAsync(CancellationToken ct) =>
            _context.parametroLogistica.AsNoTracking()
                .OrderBy(x => x.clave)
                .ProjectTo<ParametroLogisticaDto>(_mapper.ConfigurationProvider).ToListAsync(ct);

        // TimeOnly → "HH:mm" se arma en memoria (son pocas filas).
        private async Task<List<RestriccionCirculacionDto>> RestriccionAsync(bool todos, CancellationToken ct)
        {
            var franjas = await _context.restriccionCirculacion.AsNoTracking()
                .Where(x => todos || x.activo)
                .OrderBy(x => x.diaSemana).ThenBy(x => x.horaInicio)
                .ToListAsync(ct);

            return franjas.Select(f => new RestriccionCirculacionDto
            {
                idRestriccion = f.idRestriccion,
                diaSemana = f.diaSemana,
                horaInicio = HoraLogistica.Formato(f.horaInicio),
                horaFin = HoraLogistica.Formato(f.horaFin),
                activo = f.activo
            }).ToList();
        }

        /// <summary>Motoristas: usuarios activos cuyo rol puede leer el submódulo Ruta del motorista (57).</summary>
        private Task<List<MotoristaDto>> ObtenerMotoristasAsync(CancellationToken ct)
        {
            var roles = _context.permiso
                .Where(p => p.idSubModulo == SubModuloLogistica.RutaMotorista && p.canRead == true)
                .Select(p => p.idRol);

            return _context.usuario.AsNoTracking()
                .Where(u => u.status == true && roles.Contains(u.idRol))
                .OrderBy(u => u.nombres).ThenBy(u => u.apellidos)
                .Select(u => new MotoristaDto
                {
                    user = u.user,
                    nombre = ((u.nombres ?? "") + " " + (u.apellidos ?? "")).Trim()
                })
                .ToListAsync(ct);
        }

        // ---------------------------------------------------------------- Mantenimiento de catálogos

        public async Task<int> CrearItemAsync(string catalogo, AddCatalogoItemDto dto, CancellationToken ct)
        {
            var nombre = dto.nombre!.Trim();

            switch (Normalizar(catalogo))
            {
                case ConceptosGasto:
                {
                    await ExigirNombreLibreAsync(_context.conceptoGasto, "idConcepto", nombre, null, ct);
                    var e = new conceptoGasto { nombre = nombre, activo = true };
                    _context.conceptoGasto.Add(e);
                    await _context.SaveChangesAsync(ct);
                    return e.idConcepto;
                }
                case TiposIncidencia:
                {
                    await ExigirNombreLibreAsync(_context.tipoIncidenciaLogistica, "idTipoIncidencia", nombre, null, ct);
                    var e = new tipoIncidenciaLogistica { nombre = nombre, activo = true };
                    _context.tipoIncidenciaLogistica.Add(e);
                    await _context.SaveChangesAsync(ct);
                    return e.idTipoIncidencia;
                }
                case MotivosNoRealizada:
                {
                    await ExigirNombreLibreAsync(_context.motivoNoRealizada, "idMotivo", nombre, null, ct);
                    var e = new motivoNoRealizada { nombre = nombre, activo = true };
                    _context.motivoNoRealizada.Add(e);
                    await _context.SaveChangesAsync(ct);
                    return e.idMotivo;
                }
                case Checklist:
                {
                    await ExigirNombreLibreAsync(_context.checklistVehiculo, "idItem", nombre, null, ct);
                    var orden = dto.orden ?? (short)((await _context.checklistVehiculo.MaxAsync(x => (short?)x.orden, ct) ?? 0) + 1);
                    var e = new checklistVehiculo { nombre = nombre, orden = orden, activo = true };
                    _context.checklistVehiculo.Add(e);
                    await _context.SaveChangesAsync(ct);
                    return e.idItem;
                }
                case Subtipos:
                {
                    if (dto.idTipoGestion is not int idTipo)
                        throw new LogisticaReglaException("El subtipo necesita el tipo de gestión (idTipoGestion).");
                    if (!await _context.tipoGestionLogistica.AnyAsync(t => t.idTipoGestion == idTipo, ct))
                        throw new LogisticaNoEncontradoException("El tipo de gestión no existe.");
                    if (await _context.subtipoGestionLogistica.AnyAsync(s => s.idTipoGestion == idTipo && s.nombre == nombre, ct))
                        throw new LogisticaConflictoException("Ya existe un subtipo con ese nombre en este tipo de gestión.");

                    var e = new subtipoGestionLogistica { idTipoGestion = idTipo, nombre = nombre, activo = true };
                    _context.subtipoGestionLogistica.Add(e);
                    await _context.SaveChangesAsync(ct);
                    return e.idSubtipo;
                }
                default:
                    throw new LogisticaNoEncontradoException("El catálogo no existe.");
            }
        }

        public async Task ActualizarItemAsync(string catalogo, int id, UpdateCatalogoItemDto dto, CancellationToken ct)
        {
            var nombre = dto.nombre!.Trim();

            switch (Normalizar(catalogo))
            {
                case ConceptosGasto:
                {
                    var e = await _context.conceptoGasto.FindAsync(new object[] { id }, ct) ?? throw NoExiste();
                    await ExigirNombreLibreAsync(_context.conceptoGasto, "idConcepto", nombre, id, ct);
                    e.nombre = nombre;
                    e.activo = dto.activo ?? e.activo;
                    break;
                }
                case TiposIncidencia:
                {
                    var e = await _context.tipoIncidenciaLogistica.FindAsync(new object[] { id }, ct) ?? throw NoExiste();
                    await ExigirNombreLibreAsync(_context.tipoIncidenciaLogistica, "idTipoIncidencia", nombre, id, ct);
                    e.nombre = nombre;
                    e.activo = dto.activo ?? e.activo;
                    break;
                }
                case MotivosNoRealizada:
                {
                    var e = await _context.motivoNoRealizada.FindAsync(new object[] { id }, ct) ?? throw NoExiste();
                    await ExigirNombreLibreAsync(_context.motivoNoRealizada, "idMotivo", nombre, id, ct);
                    e.nombre = nombre;
                    e.activo = dto.activo ?? e.activo;
                    break;
                }
                case Checklist:
                {
                    var e = await _context.checklistVehiculo.FindAsync(new object[] { id }, ct) ?? throw NoExiste();
                    await ExigirNombreLibreAsync(_context.checklistVehiculo, "idItem", nombre, id, ct);
                    e.nombre = nombre;
                    e.activo = dto.activo ?? e.activo;
                    e.orden = dto.orden ?? e.orden;
                    break;
                }
                case Subtipos:
                {
                    var e = await _context.subtipoGestionLogistica.FindAsync(new object[] { id }, ct) ?? throw NoExiste();
                    if (await _context.subtipoGestionLogistica.AnyAsync(s => s.idSubtipo != id && s.idTipoGestion == e.idTipoGestion && s.nombre == nombre, ct))
                        throw new LogisticaConflictoException("Ya existe un subtipo con ese nombre en este tipo de gestión.");
                    e.nombre = nombre;
                    e.activo = dto.activo ?? e.activo;
                    break;
                }
                default:
                    throw new LogisticaNoEncontradoException("El catálogo no existe.");
            }

            await _context.SaveChangesAsync(ct);
        }

        /// <summary>
        /// El nombre es único en cada catálogo (índice *_NOMBRE_UQ). La comparación la hace SQL Server con su
        /// intercalación, que no distingue mayúsculas, igual que el índice.
        /// </summary>
        private static async Task ExigirNombreLibreAsync<T>(DbSet<T> set, string propiedadId, string nombre, int? idActual, CancellationToken ct)
            where T : class
        {
            var repetido = await set.AnyAsync(x =>
                EF.Property<string>(x, "nombre") == nombre &&
                (idActual == null || EF.Property<int>(x, propiedadId) != idActual), ct);
            if (repetido)
                throw new LogisticaConflictoException("Ya existe un registro con ese nombre.");
        }

        private static string Normalizar(string catalogo) => catalogo?.Trim() switch
        {
            var c when string.Equals(c, ConceptosGasto, StringComparison.OrdinalIgnoreCase) => ConceptosGasto,
            var c when string.Equals(c, TiposIncidencia, StringComparison.OrdinalIgnoreCase) => TiposIncidencia,
            var c when string.Equals(c, MotivosNoRealizada, StringComparison.OrdinalIgnoreCase) => MotivosNoRealizada,
            var c when string.Equals(c, Checklist, StringComparison.OrdinalIgnoreCase) => Checklist,
            var c when string.Equals(c, Subtipos, StringComparison.OrdinalIgnoreCase) => Subtipos,
            _ => ""
        };

        private static LogisticaNoEncontradoException NoExiste() => new("El registro no existe.");

        // ---------------------------------------------------------------- Restricción de circulación

        public async Task ReemplazarRestriccionAsync(List<RestriccionFranjaDto> franjas, CancellationToken ct)
        {
            var nuevas = franjas.Select(f =>
            {
                HoraLogistica.TryParse(f.horaInicio, out var inicio);   // ya validadas
                HoraLogistica.TryParse(f.horaFin, out var fin);
                return (dia: (byte)f.diaSemana, inicio, fin, activo: f.activo ?? true);
            }).ToList();

            await using var tx = await _context.Database.BeginTransactionAsync(ct);

            var actuales = await _context.restriccionCirculacion.ToListAsync(ct);
            var porClave = actuales.ToDictionary(r => (r.diaSemana, r.horaInicio));
            var claves = nuevas.Select(n => (n.dia, n.inicio)).ToHashSet();

            // La clave única es (diaSemana, horaInicio): la misma franja se actualiza, la que ya no viene se borra.
            _context.restriccionCirculacion.RemoveRange(actuales.Where(r => !claves.Contains((r.diaSemana, r.horaInicio))));

            var agregadasInactivas = new List<restriccionCirculacion>();
            foreach (var n in nuevas)
            {
                if (porClave.TryGetValue((n.dia, n.inicio), out var existente))
                {
                    existente.horaFin = n.fin;
                    existente.activo = n.activo;
                }
                else
                {
                    // activo tiene DEFAULT 1 en la base: EF no envía false al insertar, se corrige después.
                    var nueva = new restriccionCirculacion { diaSemana = n.dia, horaInicio = n.inicio, horaFin = n.fin, activo = true };
                    _context.restriccionCirculacion.Add(nueva);
                    if (!n.activo) agregadasInactivas.Add(nueva);
                }
            }

            await _context.SaveChangesAsync(ct);

            if (agregadasInactivas.Count > 0)
            {
                agregadasInactivas.ForEach(r => r.activo = false);
                await _context.SaveChangesAsync(ct);
            }

            await tx.CommitAsync(ct);
        }

        // ---------------------------------------------------------------- Parámetros

        public async Task ActualizarParametrosAsync(List<ParametroValorDto> parametros, string usuario, CancellationToken ct)
        {
            var claves = parametros.Select(p => p.clave!.Trim()).ToList();
            var existentes = await _context.parametroLogistica
                .Where(p => claves.Contains(p.clave))
                .ToListAsync(ct);

            var faltante = claves.FirstOrDefault(c => !existentes.Any(e => string.Equals(e.clave, c, StringComparison.OrdinalIgnoreCase)));
            if (faltante is not null)
                throw new LogisticaNoEncontradoException($"El parámetro {faltante} no existe.");

            var ahora = DateTime.Now;
            foreach (var p in parametros)
            {
                var e = existentes.First(x => string.Equals(x.clave, p.clave!.Trim(), StringComparison.OrdinalIgnoreCase));
                e.valor = p.valor!.Trim();
                e.actualizadoPor = usuario;
                e.fechaActualizacion = ahora;
            }

            await _context.SaveChangesAsync(ct);
        }
    }
}
