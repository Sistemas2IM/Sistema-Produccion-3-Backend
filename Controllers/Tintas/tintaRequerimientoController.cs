using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaRequerimientoController : ControllerBase
    {
        private const string TipoExistenciaLote = "Lote";
        private const string TipoExistenciaSobrante = "Sobrante";
        private const string TipoMaquinaImpresion = "impresion";
        private const int MaxDiasCandidatos = 31;

        private readonly base_nuevaContext _context;

        public tintaRequerimientoController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaRequerimiento/get?finalizadosDesde=2026-12-01&oF=18540&idMaquina=7&idEstado=37&idEstado=38
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaRequerimientoTarjetaDto>>> GetTintaRequerimiento(
            [FromQuery] DateTime? finalizadosDesde,
            [FromQuery] int? oF,
            [FromQuery] int? idMaquina,
            [FromQuery] List<int>? idEstado)
        {
            var requerimientos = _context.tintaRequerimiento
                .AsNoTracking()
                .Where(r => !r.archivado);

            // Finalizados = Cerrada o Cancelada; sin finalizadosDesde solo se muestran los que siguen abiertos
            if (finalizadosDesde is DateTime desde)
            {
                requerimientos = requerimientos.Where(r =>
                    !(r.cancelado || r.idEstado == TintaEstados.RequerimientoCerrada || r.idEstado == TintaEstados.RequerimientoCancelada)
                    || (r.fechaCierre ?? r.fechaActualizacion) >= desde);
            }
            else
            {
                requerimientos = requerimientos.Where(r =>
                    !r.cancelado && r.idEstado != TintaEstados.RequerimientoCerrada && r.idEstado != TintaEstados.RequerimientoCancelada);
            }

            if (oF is int numeroOf)
            {
                requerimientos = requerimientos.Where(r => r.oF == numeroOf);
            }
            if (idMaquina is int maquina)
            {
                requerimientos = requerimientos.Where(r => r.idProcesoNavigation.idTableroNavigation.idMaquina == maquina);
            }
            if (idEstado is { Count: > 0 })
            {
                requerimientos = requerimientos.Where(r => idEstado.Contains(r.idEstado));
            }

            var existenciasLote = _context.vw_existenciaTinta.Where(e => e.tipoExistencia == TipoExistenciaLote);

            var filas = await requerimientos
                .OrderBy(r => r.idProcesoNavigation.fechaVencimiento)
                .ThenBy(r => r.idRequerimiento)
                .Select(r => new
                {
                    tarjeta = new TintaRequerimientoTarjetaDto
                    {
                        idRequerimiento = r.idRequerimiento,
                        oF = r.oF,
                        idProceso = r.idProceso,
                        nombreProceso = r.idProcesoNavigation.nombreTarjeta,
                        clienteOf = r.oFNavigation.clienteOf,
                        productoOf = r.oFNavigation.productoOf,
                        tipoDeOrden = r.oFNavigation.tipoDeOrden,
                        reproceso = r.oFNavigation.reproceso ?? false,
                        prioridad = null,
                        color = new TintaRequerimientoColorDto
                        {
                            idColor = r.idColor,
                            codigo = r.idColorNavigation.codigo,
                            hexadecimal = r.idColorNavigation.hexadecimal
                        },
                        idMaquina = r.idProcesoNavigation.idTableroNavigation.idMaquina,
                        nombreMaquina = r.idProcesoNavigation.idTableroNavigation.idMaquinaNavigation.nombreMaquina,
                        idMaterialPlanificado = r.idProcesoNavigation.idMaterial,
                        fechaProgramada = r.idProcesoNavigation.fechaVencimiento,
                        idEstado = r.idEstado,
                        nombreEstado = r.idEstadoNavigation.nombreEstado,
                        idEstadoPrevio = r.idEstadoPrevio,
                        nombreEstadoPrevio = r.idEstadoPrevioNavigation.nombreEstado,
                        formulador = r.formulador,
                        nombreFormulador = r.formulador == null
                            ? null
                            : r.formuladorNavigation.nombres + " " + r.formuladorNavigation.apellidos,
                        cantidadEstimada = r.cantidadEstimada,
                        coberturaPorcentaje = r.coberturaPorcentaje,
                        receta = r.idRecetaVersion == null ? null : new TintaRequerimientoRecetaDto
                        {
                            idRecetaVersion = r.idRecetaVersionNavigation.idRecetaVersion,
                            codigo = r.idRecetaVersionNavigation.idRecetaNavigation.codigo,
                            numero = r.idRecetaVersionNavigation.numero
                        },
                        ultimoIntento = r.tintaIntento
                            .OrderByDescending(i => i.numero)
                            .Select(i => new TintaRequerimientoIntentoDto
                            {
                                numero = i.numero,
                                idEstado = i.idEstado,
                                nombreEstado = i.idEstadoNavigation.nombreEstado,
                                deltaE = i.deltaE
                            })
                            .FirstOrDefault(),
                        idSobranteReservado = r.tintaSobranteidRequerimientoReservaNavigation
                            .OrderByDescending(s => s.idSobrante)
                            .Select(s => (int?)s.idSobrante)
                            .FirstOrDefault(),
                        codigoSobranteReservado = r.tintaSobranteidRequerimientoReservaNavigation
                            .OrderByDescending(s => s.idSobrante)
                            .Select(s => s.codigo)
                            .FirstOrDefault(),
                        loteActual = r.tintaLote
                            .OrderByDescending(l => l.fechaPreparacion)
                            .ThenByDescending(l => l.idLote)
                            .Select(l => new TintaRequerimientoLoteDto
                            {
                                idLote = l.idLote,
                                codigo = l.codigo,
                                existenciaGramos = existenciasLote
                                    .Where(e => e.idExistencia == l.idLote)
                                    .Select(e => e.existenciaGramos)
                                    .FirstOrDefault() ?? 0
                            })
                            .FirstOrDefault(),
                        entregasSinRecibir = r.tintaEntrega.Count(e => !e.recibido),
                        solicitudAbierta = r.idSolicitud
                            .Where(s => !s.cancelado && !s.archivado && s.idEstado != TintaEstados.SolicitudEntregada)
                            .OrderByDescending(s => s.idSolicitud)
                            .Select(s => new TintaRequerimientoSolicitudDto
                            {
                                idSolicitud = s.idSolicitud,
                                codigo = s.codigo
                            })
                            .FirstOrDefault(),
                        fechaActualizacion = r.fechaActualizacion
                    },
                    // procesoImpresora guarda los pliegos como texto
                    pliegosTexto = r.idProcesoNavigation.procesoImpresora
                        .OrderByDescending(p => p.idProcesoImpresora)
                        .Select(p => p.cantidadPliegosImprimir)
                        .FirstOrDefault()
                })
                .ToListAsync();

            var nombresMaterial = await TintaHelper.ObtenerNombresMaterialAsync(_context, filas.Select(x => x.tarjeta.idMaterialPlanificado));

            var tarjetas = filas.Select(x =>
            {
                x.tarjeta.pliegos = TintaHelper.ConvertirPliegos(x.pliegosTexto);
                if (x.tarjeta.idMaterialPlanificado != null && nombresMaterial.TryGetValue(x.tarjeta.idMaterialPlanificado, out var nombre))
                {
                    x.tarjeta.nombreMaterialPlanificado = nombre;
                }
                return x.tarjeta;
            }).ToList();

            return Ok(tarjetas);
        }

        // GET api/tintaRequerimiento/get/candidatos?desde=2026-12-01&hasta=2026-12-15&idMaquina=7&soloSinRequerimiento=false
        [HttpGet("get/candidatos")]
        public async Task<ActionResult<IEnumerable<TintaCandidatoDto>>> GetCandidatos(
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta,
            [FromQuery] int? idMaquina,
            [FromQuery] bool soloSinRequerimiento = false)
        {
            if (desde == null || hasta == null)
            {
                return BadRequest(new { mensaje = "desde y hasta son requeridos" });
            }

            var inicio = desde.Value.Date;
            var fin = hasta.Value.Date;
            if (fin < inicio)
            {
                return BadRequest(new { mensaje = "hasta no puede ser anterior a desde" });
            }
            // Se cuentan ambos extremos: del 1 al 31 de un mes son 31 días
            if ((fin - inicio).TotalDays + 1 > MaxDiasCandidatos)
            {
                return BadRequest(new { mensaje = $"El rango no puede ser mayor a {MaxDiasCandidatos} días" });
            }
            var finExclusivo = fin.AddDays(1);

            // La fecha programada es fechaVencimiento, la misma que usan los filtros de los tableros
            var procesos = _context.procesoOf
                .AsNoTracking()
                .Where(p => p.oF != null
                    && p.tipoMaquinaSAP == TipoMaquinaImpresion
                    && p.completada != true
                    && p.cancelada != true
                    && p.archivada != true
                    && p.fechaVencimiento >= inicio
                    && p.fechaVencimiento < finExclusivo);

            if (idMaquina is int maquina)
            {
                procesos = procesos.Where(p => p.idTableroNavigation.idMaquina == maquina);
            }
            if (soloSinRequerimiento)
            {
                procesos = procesos.Where(p => !p.tintaRequerimiento.Any(r => !r.archivado));
            }

            var filas = await procesos
                .OrderBy(p => p.fechaVencimiento)
                .ThenBy(p => p.oF)
                .ThenBy(p => p.idProceso)
                .Select(p => new
                {
                    candidato = new TintaCandidatoDto
                    {
                        idProceso = p.idProceso,
                        oF = p.oF!.Value,
                        nombreProceso = p.nombreTarjeta,
                        clienteOf = p.oFNavigation.clienteOf,
                        productoOf = p.oFNavigation.productoOf,
                        idMaquina = p.idTableroNavigation.idMaquina,
                        nombreMaquina = p.idTableroNavigation.idMaquinaNavigation.nombreMaquina,
                        fechaProgramada = p.fechaVencimiento,
                        idMaterial = p.idMaterial,
                        tintasProceso = p.procesoImpresora
                            .OrderByDescending(i => i.idProcesoImpresora)
                            .Select(i => i.tintas)
                            .FirstOrDefault(),
                        requerimientos = p.tintaRequerimiento
                            .Where(r => !r.archivado)
                            .OrderBy(r => r.idRequerimiento)
                            .Select(r => new TintaCandidatoRequerimientoDto
                            {
                                idRequerimiento = r.idRequerimiento,
                                idColor = r.idColor,
                                codigoColor = r.idColorNavigation.codigo,
                                idEstado = r.idEstado,
                                nombreEstado = r.idEstadoNavigation.nombreEstado
                            })
                            .ToList()
                    },
                    pliegosTexto = p.procesoImpresora
                        .OrderByDescending(i => i.idProcesoImpresora)
                        .Select(i => i.cantidadPliegosImprimir)
                        .FirstOrDefault()
                })
                .ToListAsync();

            var nombresMaterial = await TintaHelper.ObtenerNombresMaterialAsync(_context, filas.Select(x => x.candidato.idMaterial));

            var candidatos = filas.Select(x =>
            {
                x.candidato.pliegos = TintaHelper.ConvertirPliegos(x.pliegosTexto);
                if (x.candidato.idMaterial != null && nombresMaterial.TryGetValue(x.candidato.idMaterial, out var nombre))
                {
                    x.candidato.nombreMaterial = nombre;
                }
                return x.candidato;
            }).ToList();

            return Ok(candidatos);
        }

        // GET api/tintaRequerimiento/get/104
        [HttpGet("get/{id:int}")]
        public async Task<ActionResult<TintaRequerimientoDetalleDto>> GetTintaRequerimientoDetalle(int id)
        {
            var detalle = await ObtenerDetalleAsync(id);
            if (detalle == null)
            {
                return NotFound(new { mensaje = $"No se encontró el requerimiento con el id {id}" });
            }

            return Ok(detalle);
        }

        // POST api/tintaRequerimiento/post/batch
        [HttpPost("post/batch")]
        public async Task<IActionResult> PostTintaRequerimientoBatch(AddTintaRequerimientoBatchDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }
            if (dto.requerimientos is not { Count: > 0 } requerimientos)
            {
                return BadRequest(new { mensaje = "requerimientos debe tener al menos un elemento" });
            }

            // 1. Campos obligatorios y rangos de cada requerimiento
            var errores = new List<string>();
            for (var i = 0; i < requerimientos.Count; i++)
            {
                var r = requerimientos[i];
                var campo = $"requerimientos[{i}]";
                if (r == null)
                {
                    errores.Add($"{campo} viene vacío");
                    continue;
                }
                if (r.oF == null) errores.Add($"{campo}.oF es requerido");
                if (r.idProceso == null) errores.Add($"{campo}.idProceso es requerido");
                if (r.idColor == null) errores.Add($"{campo}.idColor es requerido");
                // La tabla exige cobertura > 0 (CK_TINTA_REQUERIMIENTO_COBERTURA)
                if (r.coberturaPorcentaje is decimal cobertura && (cobertura <= 0 || cobertura > 100))
                {
                    errores.Add($"{campo}.coberturaPorcentaje debe ser mayor a 0 y como máximo 100");
                }
                if (r.cantidadEstimada < 0)
                {
                    errores.Add($"{campo}.cantidadEstimada no puede ser negativa");
                }
            }
            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = "Hay datos inválidos en los requerimientos", errores });
            }

            // 2. Existencia de procesos, colores, referencias y formuladores (una consulta por tabla)
            var idsProceso = requerimientos.Select(r => r.idProceso!.Value).Distinct().ToList();
            var idsColor = requerimientos.Select(r => r.idColor!.Value).Distinct().ToList();
            var idsReferencia = requerimientos.Where(r => r.idReferencia != null).Select(r => r.idReferencia!.Value).Distinct().ToList();
            var formuladores = requerimientos.Select(r => TintaHelper.Limpiar(r.formulador)).OfType<string>().Distinct().ToList();

            var ofPorProceso = await _context.procesoOf
                .AsNoTracking()
                .Where(p => idsProceso.Contains(p.idProceso))
                .ToDictionaryAsync(p => p.idProceso, p => p.oF);
            var coloresActivos = (await _context.tintaColor
                .AsNoTracking()
                .Where(c => idsColor.Contains(c.idColor) && c.activo)
                .Select(c => c.idColor)
                .ToListAsync()).ToHashSet();
            var referenciasActivas = (await _context.tintaReferencia
                .AsNoTracking()
                .Where(r => idsReferencia.Contains(r.idReferencia) && r.activo)
                .Select(r => r.idReferencia)
                .ToListAsync()).ToHashSet();
            var formuladoresActivos = (await _context.usuario
                .AsNoTracking()
                .Where(u => formuladores.Contains(u.user) && u.status == true)
                .Select(u => u.user)
                .ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < requerimientos.Count; i++)
            {
                var r = requerimientos[i];
                var campo = $"requerimientos[{i}]";
                if (!ofPorProceso.TryGetValue(r.idProceso!.Value, out var ofProceso))
                {
                    errores.Add($"{campo}: el proceso {r.idProceso} no existe");
                }
                else if (ofProceso != r.oF)
                {
                    errores.Add($"{campo}: el proceso {r.idProceso} no pertenece a la OF {r.oF}");
                }
                if (!coloresActivos.Contains(r.idColor!.Value))
                {
                    errores.Add($"{campo}: el color {r.idColor} no existe o está inactivo");
                }
                if (r.idReferencia is int idReferencia && !referenciasActivas.Contains(idReferencia))
                {
                    errores.Add($"{campo}: la referencia {idReferencia} no existe o está inactiva");
                }
                if (TintaHelper.Limpiar(r.formulador) is string formulador && !formuladoresActivos.Contains(formulador))
                {
                    errores.Add($"{campo}: el formulador {formulador} no existe o está inactivo");
                }
            }
            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = "Hay datos inválidos en los requerimientos", errores });
            }

            // 3. Un proceso no puede tener dos requerimientos del mismo color, ni en la base ni dentro del lote enviado
            var existentes = (await _context.tintaRequerimiento
                    .AsNoTracking()
                    .Where(r => idsProceso.Contains(r.idProceso) && idsColor.Contains(r.idColor))
                    .Select(r => new { r.idRequerimiento, r.idProceso, r.idColor })
                    .ToListAsync())
                .ToDictionary(r => (r.idProceso, r.idColor), r => r.idRequerimiento);

            var duplicados = requerimientos
                .GroupBy(r => (idProceso: r.idProceso!.Value, idColor: r.idColor!.Value))
                .Where(g => g.Count() > 1 || existentes.ContainsKey(g.Key))
                .Select(g => new
                {
                    g.Key.idProceso,
                    g.Key.idColor,
                    // null cuando el duplicado está solo dentro de lo enviado
                    idRequerimientoExistente = existentes.TryGetValue(g.Key, out var idExistente) ? idExistente : (int?)null
                })
                .ToList();
            if (duplicados.Count > 0)
            {
                return Conflict(new { mensaje = "Ya existe un requerimiento con el mismo proceso y color", duplicados });
            }

            // 4. Requerimientos y su evento de creación; un solo SaveChanges los guarda en una transacción
            var ahora = DateTime.Now;
            var nuevos = requerimientos.Select(r =>
            {
                var requerimiento = new tintaRequerimiento
                {
                    oF = r.oF!.Value,
                    idProceso = r.idProceso!.Value,
                    idColor = r.idColor!.Value,
                    idReferencia = r.idReferencia,
                    coberturaPorcentaje = r.coberturaPorcentaje,
                    cantidadEstimada = r.cantidadEstimada,
                    formulador = TintaHelper.Limpiar(r.formulador),
                    idEstado = TintaEstados.RequerimientoPendiente,
                    tipoReporte = TintaEstados.TipoReporteRequerimiento,
                    cancelado = false,
                    archivado = false,
                    registradoPor = usuario,
                    fechaRegistro = ahora
                };
                requerimiento.bitacoraRequerimientoTinta.Add(new bitacoraRequerimientoTinta
                {
                    idTipoEvento = TintaEventos.Creacion,
                    comentario = TintaHelper.Limpiar(r.comentarioEvento),
                    estadoNuevo = TintaEstados.RequerimientoPendiente,
                    usuario = usuario,
                    fecha = ahora
                });
                return requerimiento;
            }).ToList();

            _context.tintaRequerimiento.AddRange(nuevos);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // Respaldo del índice único PROCESO_COLOR_TINTA_REQUERIMIENTO_UQ si otro usuario lo creó al mismo tiempo
                return Conflict(new { mensaje = "Otro usuario creó un requerimiento con el mismo proceso y color al mismo tiempo, actualice e intente de nuevo" });
            }

            var ids = nuevos.Select(r => r.idRequerimiento).ToList();
            var mensaje = ids.Count == 1 ? "1 requerimiento creado." : $"{ids.Count} requerimientos creados.";
            return StatusCode(StatusCodes.Status201Created, new { ids, message = mensaje });
        }

        // PUT api/tintaRequerimiento/put/104
        [HttpPut("put/{id:int}")]
        public async Task<ActionResult<TintaRequerimientoDetalleDto>> PutTintaRequerimiento(int id, UpdateTintaRequerimientoDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }
            if (dto.idEstadoEsperado is not int idEstadoEsperado)
            {
                return BadRequest(new { mensaje = "idEstadoEsperado es requerido" });
            }
            if (dto.eventos is not { Count: > 0 } eventos)
            {
                return BadRequest(new { mensaje = "eventos debe tener al menos un elemento" });
            }

            // 1. Validaciones que no dependen del estado actual del requerimiento
            var errores = new List<string>();
            var estadosRequerimiento = (await _context.estadosReporte
                .AsNoTracking()
                .Where(e => e.tipoReporte == TintaEstados.TipoReporteRequerimiento)
                .Select(e => e.idEstadoReporte)
                .ToListAsync()).ToHashSet();

            if (dto.idEstadoNuevo is int idEstadoNuevo)
            {
                if (idEstadoNuevo == TintaEstados.RequerimientoCerrada)
                {
                    errores.Add("Para cerrar el requerimiento (45 Cerrada) se usa el endpoint de cierre, no este");
                }
                else if (!estadosRequerimiento.Contains(idEstadoNuevo))
                {
                    errores.Add($"idEstadoNuevo {idEstadoNuevo} no es un estado de requerimiento de tinta");
                }
                if (dto.idEstadoPrevio is int idEstadoPrevio && !estadosRequerimiento.Contains(idEstadoPrevio))
                {
                    errores.Add($"idEstadoPrevio {idEstadoPrevio} no es un estado de requerimiento de tinta");
                }
            }

            if (dto.datos is { } datos)
            {
                if (datos.coberturaPorcentaje is decimal cobertura && (cobertura <= 0 || cobertura > 100))
                {
                    errores.Add("datos.coberturaPorcentaje debe ser mayor a 0 y como máximo 100");
                }
                if (datos.cantidadEstimada < 0)
                {
                    errores.Add("datos.cantidadEstimada no puede ser negativa");
                }
            }

            var tiposEvento = eventos.Where(e => e != null && e.idTipoEvento != null).Select(e => e.idTipoEvento!.Value).Distinct().ToList();
            var tiposEventoActivos = (await _context.tipoEventoBitacora
                .AsNoTracking()
                .Where(t => tiposEvento.Contains(t.idTipoEvento) && t.activo)
                .Select(t => t.idTipoEvento)
                .ToListAsync()).ToHashSet();
            var lotesEvento = eventos.Where(e => e?.idLote != null).Select(e => e!.idLote!.Value).Distinct().ToList();
            var lotesExistentes = (await _context.tintaLote
                .AsNoTracking()
                .Where(l => lotesEvento.Contains(l.idLote))
                .Select(l => l.idLote)
                .ToListAsync()).ToHashSet();
            var intentosEvento = eventos.Where(e => e?.idIntento != null).Select(e => e!.idIntento!.Value).Distinct().ToList();
            var intentosDelRequerimiento = (await _context.tintaIntento
                .AsNoTracking()
                .Where(i => intentosEvento.Contains(i.idIntento) && i.idRequerimiento == id)
                .Select(i => i.idIntento)
                .ToListAsync()).ToHashSet();

            for (var i = 0; i < eventos.Count; i++)
            {
                var evento = eventos[i];
                var campo = $"eventos[{i}]";
                if (evento == null)
                {
                    errores.Add($"{campo} viene vacío");
                    continue;
                }
                if (evento.idTipoEvento is not int idTipoEvento)
                {
                    errores.Add($"{campo}.idTipoEvento es requerido");
                }
                else if (!tiposEventoActivos.Contains(idTipoEvento))
                {
                    errores.Add($"{campo}: el tipo de evento {idTipoEvento} no existe o está inactivo");
                }
                if (evento.estadoAnterior is int anterior && !estadosRequerimiento.Contains(anterior))
                {
                    errores.Add($"{campo}.estadoAnterior {anterior} no es un estado de requerimiento de tinta");
                }
                if (evento.estadoNuevo is int nuevo && !estadosRequerimiento.Contains(nuevo))
                {
                    errores.Add($"{campo}.estadoNuevo {nuevo} no es un estado de requerimiento de tinta");
                }
                if (evento.idLote is int idLote && !lotesExistentes.Contains(idLote))
                {
                    errores.Add($"{campo}: el lote {idLote} no existe");
                }
                if (evento.idIntento is int idIntento && !intentosDelRequerimiento.Contains(idIntento))
                {
                    errores.Add($"{campo}: el intento {idIntento} no es de este requerimiento");
                }
            }
            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = "Hay datos inválidos en la solicitud", errores });
            }

            // 2. Con la fila bloqueada: estado esperado, archivado y datos que dependen del requerimiento
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var requerimiento = await TintaHelper.BloquearRequerimientoAsync(_context, id);
            if (requerimiento == null)
            {
                return NotFound(new { mensaje = $"No se encontró el requerimiento con el id {id}" });
            }
            if (requerimiento.archivado && dto.archivado != false)
            {
                return Conflict(new { mensaje = "El requerimiento está archivado; para modificarlo primero se debe desarchivar (archivado: false)" });
            }
            if (requerimiento.idEstado != idEstadoEsperado)
            {
                return Conflict(new
                {
                    mensaje = "El requerimiento cambió de estado; actualice e intente de nuevo",
                    idEstadoActual = requerimiento.idEstado
                });
            }

            if (dto.datos is { } nuevosDatos)
            {
                // Se exige activo solo si el valor cambia, para poder guardar sin tocar una referencia o formulador ya dados de baja
                if (nuevosDatos.idReferencia is int idReferencia && idReferencia != requerimiento.idReferencia
                    && !await _context.tintaReferencia.AnyAsync(r => r.idReferencia == idReferencia && r.activo))
                {
                    errores.Add($"datos: la referencia {idReferencia} no existe o está inactiva");
                }

                var formulador = TintaHelper.Limpiar(nuevosDatos.formulador);
                if (formulador != null && !string.Equals(formulador, requerimiento.formulador, StringComparison.OrdinalIgnoreCase)
                    && await TintaHelper.ObtenerUsuarioActivoAsync(_context, formulador) == null)
                {
                    errores.Add($"datos: el formulador {formulador} no existe o está inactivo");
                }

                if (nuevosDatos.idRecetaVersion is int idRecetaVersion)
                {
                    var colorReceta = await _context.tintaRecetaVersion
                        .Where(v => v.idRecetaVersion == idRecetaVersion)
                        .Select(v => (int?)v.idRecetaNavigation.idColor)
                        .FirstOrDefaultAsync();
                    if (colorReceta == null)
                    {
                        errores.Add($"datos: la versión de receta {idRecetaVersion} no existe");
                    }
                    else if (colorReceta != requerimiento.idColor)
                    {
                        errores.Add($"datos: la versión de receta {idRecetaVersion} es de otro color");
                    }
                }

                if (errores.Count > 0)
                {
                    return BadRequest(new { mensaje = "Hay datos inválidos en la solicitud", errores });
                }

                requerimiento.idReferencia = nuevosDatos.idReferencia;
                requerimiento.coberturaPorcentaje = nuevosDatos.coberturaPorcentaje;
                requerimiento.cantidadEstimada = nuevosDatos.cantidadEstimada;
                requerimiento.idRecetaVersion = nuevosDatos.idRecetaVersion;
                requerimiento.formulador = formulador;
            }

            // 3. Estado, bajas lógicas y eventos
            if (dto.idEstadoNuevo is int estadoNuevo)
            {
                requerimiento.idEstado = estadoNuevo;
                requerimiento.idEstadoPrevio = dto.idEstadoPrevio;
            }
            if (dto.cancelado is bool cancelado)
            {
                requerimiento.cancelado = cancelado;
            }
            if (dto.archivado is bool archivado)
            {
                requerimiento.archivado = archivado;
            }

            var ahora = DateTime.Now;
            requerimiento.actualizadoPor = usuario;
            requerimiento.fechaActualizacion = ahora;

            foreach (var evento in eventos)
            {
                _context.bitacoraRequerimientoTinta.Add(new bitacoraRequerimientoTinta
                {
                    idRequerimiento = id,
                    idTipoEvento = evento.idTipoEvento!.Value,
                    comentario = TintaHelper.Limpiar(evento.comentario),
                    estadoAnterior = evento.estadoAnterior,
                    estadoNuevo = evento.estadoNuevo,
                    idIntento = evento.idIntento,
                    idLote = evento.idLote,
                    usuario = usuario,
                    fecha = ahora
                });
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await ObtenerDetalleAsync(id));
        }

        // Detalle completo; también lo devuelven las acciones sobre el requerimiento. La bitácora se pide aparte (T17)
        private async Task<TintaRequerimientoDetalleDto?> ObtenerDetalleAsync(int id)
        {
            var encabezado = await _context.tintaRequerimiento
                .AsNoTracking()
                .Where(r => r.idRequerimiento == id)
                .Select(r => new
                {
                    detalle = new TintaRequerimientoDetalleDto
                    {
                        idRequerimiento = r.idRequerimiento,
                        oF = r.oF,
                        idProceso = r.idProceso,
                        nombreProceso = r.idProcesoNavigation.nombreTarjeta,
                        clienteOf = r.oFNavigation.clienteOf,
                        productoOf = r.oFNavigation.productoOf,
                        tipoDeOrden = r.oFNavigation.tipoDeOrden,
                        reproceso = r.oFNavigation.reproceso ?? false,
                        prioridad = null,
                        color = new TintaRequerimientoColorDto
                        {
                            idColor = r.idColor,
                            codigo = r.idColorNavigation.codigo,
                            hexadecimal = r.idColorNavigation.hexadecimal
                        },
                        idMaquina = r.idProcesoNavigation.idTableroNavigation.idMaquina,
                        nombreMaquina = r.idProcesoNavigation.idTableroNavigation.idMaquinaNavigation.nombreMaquina,
                        idMaterialPlanificado = r.idProcesoNavigation.idMaterial,
                        fechaProgramada = r.idProcesoNavigation.fechaVencimiento,
                        tintasProceso = r.idProcesoNavigation.procesoImpresora
                            .OrderByDescending(p => p.idProcesoImpresora)
                            .Select(p => p.tintas)
                            .FirstOrDefault(),
                        idReferencia = r.idReferencia,
                        nombreReferencia = r.idReferenciaNavigation.nombre,
                        coberturaPorcentaje = r.coberturaPorcentaje,
                        cantidadEstimada = r.cantidadEstimada,
                        idEstado = r.idEstado,
                        nombreEstado = r.idEstadoNavigation.nombreEstado,
                        idEstadoPrevio = r.idEstadoPrevio,
                        nombreEstadoPrevio = r.idEstadoPrevioNavigation.nombreEstado,
                        fechaCierre = r.fechaCierre,
                        cancelado = r.cancelado,
                        archivado = r.archivado,
                        formulador = r.formulador,
                        nombreFormulador = r.formulador == null ? null : r.formuladorNavigation.nombres + " " + r.formuladorNavigation.apellidos,
                        registradoPor = r.registradoPor,
                        nombreRegistradoPor = r.registradoPorNavigation.nombres + " " + r.registradoPorNavigation.apellidos,
                        fechaRegistro = r.fechaRegistro,
                        actualizadoPor = r.actualizadoPor,
                        nombreActualizadoPor = r.actualizadoPor == null ? null : r.actualizadoPorNavigation.nombres + " " + r.actualizadoPorNavigation.apellidos,
                        fechaActualizacion = r.fechaActualizacion
                    },
                    pliegosTexto = r.idProcesoNavigation.procesoImpresora
                        .OrderByDescending(p => p.idProcesoImpresora)
                        .Select(p => p.cantidadPliegosImprimir)
                        .FirstOrDefault(),
                    r.idRecetaVersion
                })
                .FirstOrDefaultAsync();

            if (encabezado == null)
            {
                return null;
            }

            var detalle = encabezado.detalle;
            detalle.pliegos = TintaHelper.ConvertirPliegos(encabezado.pliegosTexto);

            if (encabezado.idRecetaVersion is int idRecetaVersion)
            {
                detalle.recetaVersion = await _context.tintaRecetaVersion
                    .AsNoTracking()
                    .Where(v => v.idRecetaVersion == idRecetaVersion)
                    .Select(v => new TintaDetalleRecetaVersionDto
                    {
                        idRecetaVersion = v.idRecetaVersion,
                        idReceta = v.idReceta,
                        codigoReceta = v.idRecetaNavigation.codigo,
                        numero = v.numero,
                        idMaterial = v.idMaterial,
                        componentes = v.tintaRecetaComponente
                            .OrderBy(c => c.idRecetaComponente)
                            .Select(c => new TintaDetalleRecetaComponenteDto
                            {
                                idTintaBase = c.idTintaBase,
                                itemCodeSap = c.idTintaBaseNavigation.itemCodeSap,
                                descripcion = c.idTintaBaseNavigation.descripcion,
                                gramosBase = c.gramosBase
                            })
                            .ToList()
                    })
                    .AsSplitQuery()
                    .FirstOrDefaultAsync();
            }

            detalle.intentos = await _context.tintaIntento
                .AsNoTracking()
                .Where(i => i.idRequerimiento == id)
                .OrderBy(i => i.numero)
                .Select(i => new TintaDetalleIntentoDto
                {
                    idIntento = i.idIntento,
                    numero = i.numero,
                    tipoIntento = i.tipoIntento,
                    idRecetaVersionBase = i.idRecetaVersionBase,
                    codigoRecetaBase = i.idRecetaVersionBaseNavigation.idRecetaNavigation.codigo,
                    numeroVersionBase = i.idRecetaVersionBase == null ? null : i.idRecetaVersionBaseNavigation.numero,
                    idMaterial = i.idMaterial,
                    idReferencia = i.idReferencia,
                    nombreReferencia = i.idReferenciaNavigation.nombre,
                    formulador = i.formulador,
                    nombreFormulador = i.formulador == null ? null : i.formuladorNavigation.nombres + " " + i.formuladorNavigation.apellidos,
                    cieL = i.cieL,
                    cieA = i.cieA,
                    cieB = i.cieB,
                    deltaE = i.deltaE,
                    densidad = i.densidad,
                    blancura = i.blancura,
                    justificacion = i.justificacion,
                    observaciones = i.observaciones,
                    evaluadoPor = i.evaluadoPor,
                    nombreEvaluadoPor = i.evaluadoPor == null ? null : i.evaluadoPorNavigation.nombres + " " + i.evaluadoPorNavigation.apellidos,
                    fechaEvaluacion = i.fechaEvaluacion,
                    resultadoVisual = i.resultadoVisual,
                    idMotivoRechazo = i.idMotivoRechazo,
                    nombreMotivoRechazo = i.idMotivoRechazoNavigation.nombre,
                    comentarioEvaluacion = i.comentarioEvaluacion,
                    idEstado = i.idEstado,
                    nombreEstado = i.idEstadoNavigation.nombreEstado,
                    fechaRegistro = i.fechaRegistro,
                    componentes = i.tintaIntentoComponente
                        .OrderBy(c => c.idIntentoComponente)
                        .Select(c => new TintaDetalleIntentoComponenteDto
                        {
                            idIntentoComponente = c.idIntentoComponente,
                            idTintaBase = c.idTintaBase,
                            itemCodeSap = c.idTintaBaseNavigation.itemCodeSap,
                            descripcion = c.idTintaBaseNavigation.descripcion,
                            marca = c.idTintaBaseNavigation.marca,
                            gramosBase = c.gramosBase
                        })
                        .ToList()
                })
                .AsSplitQuery()
                .ToListAsync();

            // Lotes propios más los compartidos que recibió por entregas o por "Usar lote existente" (bitácora)
            var idsLote = _context.tintaLote.Where(l => l.idRequerimientoOrigen == id).Select(l => l.idLote)
                .Union(_context.tintaEntrega.Where(e => e.idRequerimiento == id).Select(e => e.idLote))
                .Union(_context.bitacoraRequerimientoTinta.Where(b => b.idRequerimiento == id && b.idLote != null).Select(b => b.idLote!.Value));

            var existenciasLote = _context.vw_existenciaTinta.Where(e => e.tipoExistencia == TipoExistenciaLote);

            detalle.lotes = await _context.tintaLote
                .AsNoTracking()
                .Where(l => idsLote.Contains(l.idLote))
                .OrderBy(l => l.fechaPreparacion)
                .ThenBy(l => l.idLote)
                .Select(l => new TintaDetalleLoteDto
                {
                    idLote = l.idLote,
                    codigo = l.codigo,
                    esPropio = l.idRequerimientoOrigen == id,
                    idRequerimientoOrigen = l.idRequerimientoOrigen,
                    oFOrigen = l.idRequerimientoOrigenNavigation.oF,
                    idRecetaVersion = l.idRecetaVersion,
                    codigoReceta = l.idRecetaVersionNavigation.idRecetaNavigation.codigo,
                    numeroVersion = l.idRecetaVersionNavigation.numero,
                    cantidadSugerida = l.cantidadSugerida,
                    cantidadPreparada = l.cantidadPreparada,
                    ubicacion = l.ubicacion,
                    formulador = l.formulador,
                    nombreFormulador = l.formulador == null ? null : l.formuladorNavigation.nombres + " " + l.formuladorNavigation.apellidos,
                    fechaPreparacion = l.fechaPreparacion,
                    existenciaGramos = existenciasLote
                        .Where(e => e.idExistencia == l.idLote)
                        .Select(e => e.existenciaGramos)
                        .FirstOrDefault() ?? 0,
                    componentes = l.tintaLoteComponente
                        .OrderBy(c => c.idLoteComponente)
                        .Select(c => new TintaDetalleLoteComponenteDto
                        {
                            idLoteComponente = c.idLoteComponente,
                            idTintaBase = c.idTintaBase,
                            idSobrante = c.idSobrante,
                            codigoSobrante = c.idSobranteNavigation.codigo,
                            // Un componente es una tinta base o un sobrante reutilizado
                            descripcion = c.idTintaBase != null
                                ? c.idTintaBaseNavigation.descripcion
                                : "Sobrante " + c.idSobranteNavigation.codigo,
                            gramosCalculados = c.gramosCalculados,
                            gramosReales = c.gramosReales,
                            esAjuste = c.esAjuste,
                            idIntentoAjuste = c.idIntentoAjuste,
                            numeroIntentoAjuste = c.idIntentoAjuste == null ? null : c.idIntentoAjusteNavigation.numero
                        })
                        .ToList(),
                    balance = _context.vw_balanceLoteTinta
                        .Where(b => b.idLote == l.idLote)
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
                .AsSplitQuery()
                .ToListAsync();

            detalle.entregas = await _context.tintaEntrega
                .AsNoTracking()
                .Where(e => e.idRequerimiento == id)
                .OrderBy(e => e.numero)
                .Select(e => new TintaDetalleEntregaDto
                {
                    idEntrega = e.idEntrega,
                    numero = e.numero,
                    idLote = e.idLote,
                    codigoLote = e.idLoteNavigation.codigo,
                    cantidad = e.cantidad,
                    idMaquina = e.idMaquina,
                    nombreMaquina = e.idMaquinaNavigation.nombreMaquina,
                    entregadoPor = e.entregadoPor,
                    nombreEntregadoPor = e.entregadoPor == null ? null : e.entregadoPorNavigation.nombres + " " + e.entregadoPorNavigation.apellidos,
                    fechaEntrega = e.fechaEntrega,
                    recibido = e.recibido,
                    cantidadRecibida = e.cantidadRecibida,
                    recibidoPor = e.recibidoPor,
                    nombreRecibidoPor = e.recibidoPor == null ? null : e.recibidoPorNavigation.nombres + " " + e.recibidoPorNavigation.apellidos,
                    fechaRecepcion = e.fechaRecepcion
                })
                .ToListAsync();

            detalle.devoluciones = await _context.tintaDevolucion
                .AsNoTracking()
                .Where(d => d.idRequerimiento == id)
                .OrderBy(d => d.fechaDevolucion)
                .ThenBy(d => d.idDevolucion)
                .Select(d => new TintaDetalleDevolucionDto
                {
                    idDevolucion = d.idDevolucion,
                    idLote = d.idLote,
                    codigoLote = d.idLoteNavigation.codigo,
                    cantidad = d.cantidad,
                    utilizable = d.utilizable,
                    idSobrante = d.idSobrante,
                    codigoSobrante = d.idSobranteNavigation.codigo,
                    idMotivoDesecho = d.idMotivoDesecho,
                    nombreMotivoDesecho = d.idMotivoDesechoNavigation.nombre,
                    fechaDevolucion = d.fechaDevolucion,
                    registradoPor = d.registradoPor,
                    nombreRegistradoPor = d.registradoPor == null ? null : d.registradoPorNavigation.nombres + " " + d.registradoPorNavigation.apellidos
                })
                .ToListAsync();

            var existenciasSobrante = _context.vw_existenciaTinta.Where(e => e.tipoExistencia == TipoExistenciaSobrante);

            detalle.sobranteReservado = await _context.tintaSobrante
                .AsNoTracking()
                .Where(s => s.idRequerimientoReserva == id)
                .OrderByDescending(s => s.idSobrante)
                .Select(s => new TintaDetalleSobranteDto
                {
                    idSobrante = s.idSobrante,
                    codigo = s.codigo,
                    existenciaGramos = existenciasSobrante
                        .Where(e => e.idExistencia == s.idSobrante)
                        .Select(e => e.existenciaGramos)
                        .FirstOrDefault() ?? 0,
                    ubicacion = s.ubicacion
                })
                .FirstOrDefaultAsync();

            detalle.solicitudes = await _context.tintaRequerimiento
                .AsNoTracking()
                .Where(r => r.idRequerimiento == id)
                .SelectMany(r => r.idSolicitud)
                .Where(s => !s.archivado)
                .OrderBy(s => s.idSolicitud)
                .Select(s => new TintaDetalleSolicitudDto
                {
                    idSolicitud = s.idSolicitud,
                    codigo = s.codigo,
                    idEstado = s.idEstado,
                    nombreEstado = s.idEstadoNavigation.nombreEstado
                })
                .ToListAsync();

            detalle.asignaciones = await _context.tintaAsignacionConsumo
                .AsNoTracking()
                .Where(a => a.idRequerimiento == id)
                .OrderBy(a => a.fechaRegistro)
                .ThenBy(a => a.idAsignacion)
                .Select(a => new TintaDetalleAsignacionDto
                {
                    idAsignacion = a.idAsignacion,
                    idLote = a.idLote,
                    codigoLote = a.idLoteNavigation.codigo,
                    cantidad = a.cantidad,
                    metodo = a.metodo,
                    registradoPor = a.registradoPor,
                    nombreRegistradoPor = a.registradoPor == null ? null : a.registradoPorNavigation.nombres + " " + a.registradoPorNavigation.apellidos,
                    fechaRegistro = a.fechaRegistro
                })
                .ToListAsync();

            var nombresMaterial = await TintaHelper.ObtenerNombresMaterialAsync(_context,
                new[] { detalle.idMaterialPlanificado, detalle.recetaVersion?.idMaterial }
                    .Concat(detalle.intentos.Select(i => i.idMaterial)));

            detalle.nombreMaterialPlanificado = NombreMaterial(nombresMaterial, detalle.idMaterialPlanificado);
            if (detalle.recetaVersion != null)
            {
                detalle.recetaVersion.nombreMaterial = NombreMaterial(nombresMaterial, detalle.recetaVersion.idMaterial);
            }
            foreach (var intento in detalle.intentos)
            {
                intento.nombreMaterial = NombreMaterial(nombresMaterial, intento.idMaterial);
            }

            return detalle;
        }

        private static string? NombreMaterial(Dictionary<string, string> nombres, string? idMaterial) =>
            idMaterial != null && nombres.TryGetValue(idMaterial, out var nombre) ? nombre : null;
    }
}
