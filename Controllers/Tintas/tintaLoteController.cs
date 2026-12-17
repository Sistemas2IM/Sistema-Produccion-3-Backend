using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaLoteController : ControllerBase
    {
        private const string TipoExistenciaLote = "Lote";
        private const string MensajeDatosInvalidos = "Hay datos inválidos en la solicitud";
        private const int MaxUbicacion = 60;
        private const decimal MaxGramos = 1_000_000_000;

        private readonly base_nuevaContext _context;

        public tintaLoteController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaLote/get?soloConExistencia=true&desde=2026-12-01&idColor=12
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaLoteListaDto>>> GetTintaLote(
            [FromQuery] DateTime? desde,
            [FromQuery] int? idColor,
            [FromQuery] bool soloConExistencia = true)
        {
            var lotes = _context.tintaLote.AsNoTracking();

            if (desde is DateTime fecha)
            {
                lotes = lotes.Where(l => l.fechaPreparacion >= fecha);
            }
            if (idColor is int color)
            {
                lotes = lotes.Where(l => l.idRecetaVersionNavigation.idRecetaNavigation.idColor == color);
            }

            var existencias = _context.vw_existenciaTinta.Where(e => e.tipoExistencia == TipoExistenciaLote);

            // Existencia desde vw_existenciaTinta; un lote sin movimientos queda en 0
            var conExistencia = from l in lotes
                                join e in existencias on (int?)l.idLote equals e.idExistencia into ex
                                from e in ex.DefaultIfEmpty()
                                select new { l, existencia = e.existenciaGramos ?? 0 };

            if (soloConExistencia)
            {
                conExistencia = conExistencia.Where(x => x.existencia > 0);
            }

            var resultado = await conExistencia
                .OrderByDescending(x => x.l.fechaPreparacion)
                .ThenByDescending(x => x.l.idLote)
                .Select(x => new TintaLoteListaDto
                {
                    idLote = x.l.idLote,
                    codigo = x.l.codigo,
                    color = new TintaRequerimientoColorDto
                    {
                        idColor = x.l.idRecetaVersionNavigation.idRecetaNavigation.idColor,
                        codigo = x.l.idRecetaVersionNavigation.idRecetaNavigation.idColorNavigation.codigo,
                        hexadecimal = x.l.idRecetaVersionNavigation.idRecetaNavigation.idColorNavigation.hexadecimal
                    },
                    idRequerimientoOrigen = x.l.idRequerimientoOrigen,
                    oFOrigen = x.l.idRequerimientoOrigenNavigation.oF,
                    idRecetaVersion = x.l.idRecetaVersion,
                    codigoReceta = x.l.idRecetaVersionNavigation.idRecetaNavigation.codigo,
                    numeroVersion = x.l.idRecetaVersionNavigation.numero,
                    idMaterial = x.l.idRecetaVersionNavigation.idMaterial,
                    nombreMaterial = x.l.idRecetaVersionNavigation.idMaterialNavigation.nombreMaterial,
                    cantidadPreparada = x.l.cantidadPreparada,
                    ubicacion = x.l.ubicacion,
                    fechaPreparacion = x.l.fechaPreparacion,
                    existenciaGramos = x.existencia,
                    entregadoSinRecibirGramos = x.l.tintaEntrega.Where(e => !e.recibido).Sum(e => (decimal?)e.cantidad) ?? 0,
                    balance = _context.vw_balanceLoteTinta
                        .Where(b => b.idLote == x.l.idLote)
                        .Select(b => new TintaDetalleBalanceDto
                        {
                            preparadoGramos = b.preparadoGramos ?? 0,
                            entregadoGramos = b.entregadoGramos,
                            recibidoGramos = b.recibidoGramos,
                            devueltoGramos = b.devueltoGramos,
                            desechoProduccionGramos = b.desechoProduccionGramos,
                            desechoLaboratorioGramos = b.desechoLaboratorioGramos,
                            remanenteLaboratorioGramos = b.remanenteLaboratorioGramos,
                            consumoProduccionGramos = b.consumoProduccionGramos ?? 0
                        })
                        .FirstOrDefault()
                })
                .ToListAsync();

            return Ok(resultado);
        }

        // GET api/tintaLote/get/compartibles?idColor=12&idMaterial=0200300482&preparadosDesde=2026-12-15T06:00:00&excluirRequerimiento=104
        [HttpGet("get/compartibles")]
        public async Task<ActionResult<IEnumerable<TintaLoteCompartibleDto>>> GetCompartibles(
            [FromQuery] int? idColor,
            [FromQuery] string? idMaterial,
            [FromQuery] DateTime? preparadosDesde,
            [FromQuery] int? excluirRequerimiento)
        {
            if (idColor is not int color)
            {
                return BadRequest(new { mensaje = "idColor es requerido" });
            }
            if (preparadosDesde is not DateTime desde)
            {
                return BadRequest(new { mensaje = "preparadosDesde es requerido" });
            }

            var existencias = _context.vw_existenciaTinta.Where(e => e.tipoExistencia == TipoExistenciaLote);

            // Lotes del color preparados en el turno, con su existencia en laboratorio
            var lotes = _context.tintaLote
                .AsNoTracking()
                .Where(l => l.idRecetaVersionNavigation.idRecetaNavigation.idColor == color && l.fechaPreparacion >= desde);

            if (TintaHelper.Limpiar(idMaterial) is string material)
            {
                lotes = lotes.Where(l => l.idRecetaVersionNavigation.idMaterial == material);
            }
            if (excluirRequerimiento is int excluir)
            {
                lotes = lotes.Where(l => l.idRequerimientoOrigen != excluir);
            }

            var resultado = await lotes
                .Select(l => new
                {
                    lote = l,
                    existencia = existencias.Where(e => e.idExistencia == l.idLote).Select(e => e.existenciaGramos).FirstOrDefault() ?? 0
                })
                .Where(x => x.existencia > 0)
                .OrderByDescending(x => x.lote.fechaPreparacion)
                .ThenByDescending(x => x.lote.idLote)
                .Select(x => new TintaLoteCompartibleDto
                {
                    idLote = x.lote.idLote,
                    codigo = x.lote.codigo,
                    idRequerimientoOrigen = x.lote.idRequerimientoOrigen,
                    oFOrigen = x.lote.idRequerimientoOrigenNavigation.oF,
                    idRecetaVersion = x.lote.idRecetaVersion,
                    codigoReceta = x.lote.idRecetaVersionNavigation.idRecetaNavigation.codigo,
                    numeroVersion = x.lote.idRecetaVersionNavigation.numero,
                    idMaterial = x.lote.idRecetaVersionNavigation.idMaterial,
                    nombreMaterial = x.lote.idRecetaVersionNavigation.idMaterialNavigation.nombreMaterial,
                    fechaPreparacion = x.lote.fechaPreparacion,
                    cantidadPreparada = x.lote.cantidadPreparada,
                    existenciaGramos = x.existencia,
                    ubicacion = x.lote.ubicacion
                })
                .ToListAsync();

            return Ok(resultado);
        }

        // POST api/tintaLote/post
        [HttpPost("post")]
        public async Task<ActionResult<TintaRequerimientoDetalleDto>> PostTintaLote(AddTintaLoteDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }
            if (dto.idRequerimiento is not int idRequerimiento)
            {
                return BadRequest(new { mensaje = "idRequerimiento es requerido" });
            }
            if (dto.idEstadoRequerimientoEsperado is not int idEstadoEsperado)
            {
                return BadRequest(new { mensaje = "idEstadoRequerimientoEsperado es requerido" });
            }
            if (dto.lote is not { } lote)
            {
                return BadRequest(new { mensaje = "lote es requerido" });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            var componentes = dto.componentes ?? new List<TintaLoteComponenteDatosDto>();
            var movimientos = dto.movimientos ?? new List<TintaMovimientoDto>();
            var eventos = dto.eventos ?? new List<TintaRequerimientoEventoDto>();

            if (lote.idRecetaVersion == null) errores.Add("lote.idRecetaVersion es requerido");
            if (lote.cantidadPreparada is not decimal preparada || preparada <= 0 || preparada >= MaxGramos) errores.Add("lote.cantidadPreparada debe ser mayor a 0");
            if (lote.cantidadSugerida is < 0 or >= MaxGramos) errores.Add("lote.cantidadSugerida no puede ser negativa");
            if (TintaHelper.Limpiar(lote.ubicacion)?.Length > MaxUbicacion) errores.Add($"lote.ubicacion no puede exceder {MaxUbicacion} caracteres");

            var formulador = TintaHelper.Limpiar(lote.formulador);
            if (formulador == null)
            {
                errores.Add("lote.formulador es requerido");
            }
            else if (await TintaHelper.ObtenerUsuarioActivoAsync(_context, formulador) == null)
            {
                errores.Add($"lote.formulador {formulador} no existe o está inactivo");
            }

            if (componentes.Count == 0)
            {
                errores.Add("componentes debe tener al menos un elemento");
            }
            await ValidarComponentesAsync(componentes, errores);
            await TintaMovimientos.ValidarAsync(_context, movimientos, new TintaMovimientos.Referencias(componentes: componentes.Count, loteNuevo: true), errores);

            var estadosRequerimiento = await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteRequerimiento);
            TintaHelper.ValidarEstadoNuevo(dto.idEstadoRequerimientoNuevo, estadosRequerimiento, "idEstadoRequerimientoNuevo", errores);
            await TintaHelper.ValidarEventosAsync(_context, eventos, idRequerimiento, estadosRequerimiento, errores);

            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Con el requerimiento bloqueado: estado esperado, versión de receta del mismo color y existencia
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var (requerimiento, rechazo) = await TintaHelper.BloquearYValidarRequerimientoAsync(_context, idRequerimiento, idEstadoEsperado);
            if (rechazo != null)
            {
                return rechazo;
            }

            var colorReceta = await _context.tintaRecetaVersion
                .Where(v => v.idRecetaVersion == lote.idRecetaVersion)
                .Select(v => (int?)v.idRecetaNavigation.idColor)
                .FirstOrDefaultAsync();
            if (colorReceta == null)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores = new[] { $"lote.idRecetaVersion {lote.idRecetaVersion} no existe" } });
            }
            if (colorReceta != requerimiento!.idColor)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores = new[] { $"lote.idRecetaVersion {lote.idRecetaVersion} es de otro color" } });
            }

            var sinExistencia = await TintaMovimientos.VerificarExistenciaAsync(_context, movimientos);
            if (sinExistencia != null)
            {
                return Conflict(sinExistencia);
            }

            // 3. Lote con código LT-AA-#### (correlativo por año), componentes, movimientos y transición
            var ahora = DateTime.Now;
            var nuevo = new tintaLote
            {
                codigo = await SiguienteCodigoLoteAsync(ahora),
                idRequerimientoOrigen = idRequerimiento,
                idRecetaVersion = lote.idRecetaVersion!.Value,
                cantidadSugerida = lote.cantidadSugerida,
                cantidadPreparada = lote.cantidadPreparada!.Value,
                ubicacion = TintaHelper.Limpiar(lote.ubicacion),
                formulador = formulador!,
                fechaPreparacion = ahora,
                registradoPor = usuario,
                fechaRegistro = ahora
            };
            var componentesNuevos = CrearComponentes(componentes, nuevo, esAjuste: false, idIntentoAjuste: null, usuario, ahora);
            _context.tintaLote.Add(nuevo);

            var destinos = new TintaMovimientos.Destinos { loteNuevo = nuevo, componentes = componentesNuevos };
            foreach (var movimiento in movimientos)
            {
                _context.tintaMovimiento.Add(TintaMovimientos.Crear(movimiento, idRequerimiento, usuario, ahora, destinos));
            }

            TintaHelper.RegistrarTransicion(_context, requerimiento, dto.idEstadoRequerimientoNuevo, eventos, usuario, ahora, loteNuevo: nuevo);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaRequerimientoDetalle.ObtenerAsync(_context, idRequerimiento));
        }

        // POST api/tintaLote/post/412/ajuste
        [HttpPost("post/{id:int}/ajuste")]
        public async Task<ActionResult<TintaRequerimientoDetalleDto>> PostAjuste(int id, AjusteTintaLoteDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }
            if (dto.idRequerimiento is not int idRequerimiento)
            {
                return BadRequest(new { mensaje = "idRequerimiento es requerido" });
            }
            if (dto.idEstadoRequerimientoEsperado is not int idEstadoEsperado)
            {
                return BadRequest(new { mensaje = "idEstadoRequerimientoEsperado es requerido" });
            }
            if (!await _context.tintaLote.AnyAsync(l => l.idLote == id))
            {
                return NotFound(new { mensaje = $"No se encontró el lote con el id {id}" });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            var componentes = dto.componentes ?? new List<TintaLoteComponenteDatosDto>();
            var movimientos = dto.movimientos ?? new List<TintaMovimientoDto>();
            var eventos = dto.eventos ?? new List<TintaRequerimientoEventoDto>();

            // Los componentes de ajuste exigen el intento que los originó (CK_TINTA_LOTE_COMPONENTE_AJUSTE)
            if (dto.idIntentoAjuste is not int idIntentoAjuste)
            {
                errores.Add("idIntentoAjuste es requerido");
            }
            else
            {
                var intento = await _context.tintaIntento
                    .Where(i => i.idIntento == idIntentoAjuste)
                    .Select(i => new { i.idRequerimiento, i.idEstado })
                    .FirstOrDefaultAsync();
                if (intento == null || intento.idRequerimiento != idRequerimiento)
                {
                    errores.Add($"idIntentoAjuste {idIntentoAjuste} no es un intento de este requerimiento");
                }
                else if (intento.idEstado != TintaEstados.IntentoAprobado)
                {
                    errores.Add($"idIntentoAjuste {idIntentoAjuste} debe estar aprobado");
                }
            }

            if (componentes.Count == 0)
            {
                errores.Add("componentes debe tener al menos un elemento");
            }
            await ValidarComponentesAsync(componentes, errores);
            await TintaMovimientos.ValidarAsync(_context, movimientos, new TintaMovimientos.Referencias(componentes: componentes.Count), errores);

            var recibidoPor = TintaHelper.Limpiar(dto.entrega?.recibidoPor);
            if (dto.entrega is not { } entrega)
            {
                errores.Add("entrega es requerida");
            }
            else
            {
                if (entrega.cantidad is not decimal cantidad || cantidad <= 0 || cantidad >= MaxGramos) errores.Add("entrega.cantidad debe ser mayor a 0");
                if (entrega.cantidadRecibida is not decimal recibida || recibida < 0 || recibida >= MaxGramos) errores.Add("entrega.cantidadRecibida es requerida y no puede ser negativa");
                if (recibidoPor == null)
                {
                    errores.Add("entrega.recibidoPor es requerido");
                }
                else if (await TintaHelper.ObtenerUsuarioActivoAsync(_context, recibidoPor) == null)
                {
                    errores.Add($"entrega.recibidoPor {recibidoPor} no existe o está inactivo");
                }
                if (entrega.idMaquina is int idMaquina && !await _context.maquinas.AnyAsync(m => m.idMaquina == idMaquina))
                {
                    errores.Add($"entrega.idMaquina {idMaquina} no existe");
                }
            }

            var estadosRequerimiento = await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteRequerimiento);
            TintaHelper.ValidarEstadoNuevo(dto.idEstadoRequerimientoNuevo, estadosRequerimiento, "idEstadoRequerimientoNuevo", errores);
            await TintaHelper.ValidarEventosAsync(_context, eventos, idRequerimiento, estadosRequerimiento, errores);

            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Con el requerimiento bloqueado: estado esperado y existencia de lo que se consume
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var (requerimiento, rechazo) = await TintaHelper.BloquearYValidarRequerimientoAsync(_context, idRequerimiento, idEstadoEsperado);
            if (rechazo != null)
            {
                return rechazo;
            }

            var sinExistencia = await TintaMovimientos.VerificarExistenciaAsync(_context, movimientos);
            if (sinExistencia != null)
            {
                return Conflict(sinExistencia);
            }

            // 3. Componentes de ajuste, entrega ya recibida (sin movimiento del lote), movimientos y transición
            var ahora = DateTime.Now;
            var lote = await _context.tintaLote.FirstAsync(l => l.idLote == id);
            var componentesNuevos = CrearComponentes(componentes, lote, esAjuste: true, dto.idIntentoAjuste, usuario, ahora);

            // El bloqueo del requerimiento evita que dos entregas tomen el mismo número
            var numeroEntrega = (await _context.tintaEntrega
                .Where(e => e.idRequerimiento == idRequerimiento)
                .MaxAsync(e => (int?)e.numero) ?? 0) + 1;
            _context.tintaEntrega.Add(new tintaEntrega
            {
                idRequerimiento = idRequerimiento,
                idLote = id,
                numero = numeroEntrega,
                cantidad = dto.entrega!.cantidad!.Value,
                idMaquina = dto.entrega.idMaquina,
                entregadoPor = usuario,
                fechaEntrega = ahora,
                recibido = true,
                cantidadRecibida = dto.entrega.cantidadRecibida,
                recibidoPor = recibidoPor,
                fechaRecepcion = ahora,
                registradoPor = usuario,
                fechaRegistro = ahora
            });

            var destinos = new TintaMovimientos.Destinos { componentes = componentesNuevos };
            foreach (var movimiento in movimientos)
            {
                _context.tintaMovimiento.Add(TintaMovimientos.Crear(movimiento, idRequerimiento, usuario, ahora, destinos));
            }

            TintaHelper.RegistrarTransicion(_context, requerimiento!, dto.idEstadoRequerimientoNuevo, eventos, usuario, ahora, dto.idIntentoAjuste);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaRequerimientoDetalle.ObtenerAsync(_context, idRequerimiento));
        }

        // Cada componente es una tinta base o un sobrante (CK_TINTA_LOTE_COMPONENTE_ORIGEN), con gramos reales > 0
        private async Task ValidarComponentesAsync(List<TintaLoteComponenteDatosDto> componentes, List<string> errores)
        {
            for (var i = 0; i < componentes.Count; i++)
            {
                var c = componentes[i];
                var campo = $"componentes[{i}]";
                if (c == null)
                {
                    errores.Add($"{campo} viene vacío");
                    continue;
                }
                if ((c.idTintaBase == null) == (c.idSobrante == null))
                {
                    errores.Add($"{campo} debe indicar exactamente uno: idTintaBase o idSobrante");
                }
                if (c.gramosReales is not decimal reales || reales <= 0 || reales >= MaxGramos)
                {
                    errores.Add($"{campo}.gramosReales debe ser mayor a 0");
                }
                if (c.gramosCalculados is < 0 or >= MaxGramos)
                {
                    errores.Add($"{campo}.gramosCalculados no puede ser negativo");
                }
            }

            var bases = componentes.Where(c => c?.idTintaBase != null).Select(c => c!.idTintaBase!.Value).Distinct().ToList();
            var sobrantes = componentes.Where(c => c?.idSobrante != null).Select(c => c!.idSobrante!.Value).Distinct().ToList();
            var basesExistentes = (await _context.tintaBase.Where(b => bases.Contains(b.idTintaBase)).Select(b => b.idTintaBase).ToListAsync()).ToHashSet();
            var sobrantesExistentes = (await _context.tintaSobrante.Where(s => sobrantes.Contains(s.idSobrante)).Select(s => s.idSobrante).ToListAsync()).ToHashSet();
            errores.AddRange(bases.Where(b => !basesExistentes.Contains(b)).Select(b => $"componentes: la tinta base {b} no existe"));
            errores.AddRange(sobrantes.Where(s => !sobrantesExistentes.Contains(s)).Select(s => $"componentes: el sobrante {s} no existe"));
        }

        private List<tintaLoteComponente> CrearComponentes(List<TintaLoteComponenteDatosDto> componentes, tintaLote lote,
            bool esAjuste, int? idIntentoAjuste, string usuario, DateTime ahora)
        {
            var nuevos = componentes.Select(c => new tintaLoteComponente
            {
                idLoteNavigation = lote,
                idTintaBase = c.idTintaBase,
                idSobrante = c.idSobrante,
                gramosCalculados = c.gramosCalculados,
                gramosReales = c.gramosReales!.Value,
                esAjuste = esAjuste,
                idIntentoAjuste = idIntentoAjuste,
                registradoPor = usuario,
                fechaRegistro = ahora
            }).ToList();
            _context.tintaLoteComponente.AddRange(nuevos);
            return nuevos;
        }

        // Siguiente código LT-AA-#### del año; bloquea los lotes del año para que dos altas no tomen el mismo
        private async Task<string> SiguienteCodigoLoteAsync(DateTime fecha)
        {
            var prefijo = $"LT-{fecha:yy}-";
            var codigos = await _context.tintaLote
                .FromSqlInterpolated($"SELECT * FROM tintaLote WITH (UPDLOCK, HOLDLOCK) WHERE codigo LIKE {prefijo + "%"}")
                .Select(l => l.codigo)
                .ToListAsync();
            var siguiente = codigos
                .Select(c => int.TryParse(c[prefijo.Length..], out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max() + 1;
            return $"{prefijo}{siguiente:D4}";
        }
    }
}
