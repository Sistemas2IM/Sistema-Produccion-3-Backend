using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaSolicitudController : ControllerBase
    {
        private const string MensajeDatosInvalidos = "Hay datos inválidos en la solicitud";
        private const string PrefijoSolicitud = "SOL-";
        private const int MaxMotivo = 300;
        private const decimal MaxCantidad = 1_000_000_000;

        private readonly base_nuevaContext _context;

        public tintaSolicitudController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaSolicitud/get?idEstado=52&idEstado=54&desde=2026-12-01&idRequerimiento=107
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<TintaSolicitudListaDto>>> GetTintaSolicitud(
            [FromQuery] List<int>? idEstado,
            [FromQuery] DateTime? desde,
            [FromQuery] int? idRequerimiento)
        {
            var solicitudes = _context.tintaSolicitud
                .AsNoTracking()
                .Where(s => !s.archivado);

            if (idEstado is { Count: > 0 })
            {
                solicitudes = solicitudes.Where(s => idEstado.Contains(s.idEstado));
            }
            if (desde is DateTime fecha)
            {
                solicitudes = solicitudes.Where(s => s.fechaSolicitud >= fecha);
            }
            if (idRequerimiento is int requerimiento)
            {
                solicitudes = solicitudes.Where(s => s.idRequerimiento.Any(r => r.idRequerimiento == requerimiento));
            }

            var filas = await solicitudes
                .OrderByDescending(s => s.fechaSolicitud)
                .ThenByDescending(s => s.idSolicitud)
                .Select(s => new
                {
                    solicitud = new TintaSolicitudListaDto
                    {
                        idSolicitud = s.idSolicitud,
                        codigo = s.codigo,
                        fechaSolicitud = s.fechaSolicitud,
                        solicitadoPor = s.solicitadoPor,
                        nombreSolicitadoPor = s.solicitadoPor == null ? null : s.solicitadoPorNavigation.nombres + " " + s.solicitadoPorNavigation.apellidos,
                        motivo = s.motivo,
                        idEstado = s.idEstado,
                        nombreEstado = s.idEstadoNavigation.nombreEstado,
                        cancelado = s.cancelado,
                        lineas = s.tintaSolicitudLinea
                            .OrderBy(l => l.idLinea)
                            .Select(l => new TintaSolicitudLineaDto
                            {
                                idLinea = l.idLinea,
                                idTintaBase = l.idTintaBase,
                                descripcion = l.idTintaBaseNavigation.descripcion,
                                unidadSap = l.idTintaBaseNavigation.unidadSap,
                                cantidadSolicitada = l.cantidadSolicitada,
                                cantidadEntregada = l.tintaSolicitudEntrega.Sum(e => (decimal?)e.cantidad) ?? 0,
                                cantidadRecibida = l.tintaSolicitudEntrega.Where(e => e.recibido).Sum(e => (decimal?)e.cantidad) ?? 0,
                                enCompras = l.enCompras
                            })
                            .ToList()
                    },
                    // procesoImpresora guarda los pliegos como texto; se convierten después
                    requerimientos = s.idRequerimiento
                        .OrderBy(r => r.idRequerimiento)
                        .Select(r => new
                        {
                            r.idRequerimiento,
                            r.oF,
                            codigoColor = r.idColorNavigation.codigo,
                            r.idColorNavigation.hexadecimal,
                            pliegosTexto = r.idProcesoNavigation.procesoImpresora
                                .OrderByDescending(p => p.idProcesoImpresora)
                                .Select(p => p.cantidadPliegosImprimir)
                                .FirstOrDefault()
                        })
                        .ToList()
                })
                .AsSplitQuery()
                .ToListAsync();

            var resultado = filas.Select(x =>
            {
                x.solicitud.requerimientos = x.requerimientos.Select(r => new TintaSolicitudRequerimientoDto
                {
                    idRequerimiento = r.idRequerimiento,
                    oF = r.oF,
                    codigoColor = r.codigoColor,
                    hexadecimal = r.hexadecimal,
                    pliegos = TintaHelper.ConvertirPliegos(r.pliegosTexto)
                }).ToList();
                return x.solicitud;
            }).ToList();

            return Ok(resultado);
        }

        // GET api/tintaSolicitud/get/88
        [HttpGet("get/{id:int}")]
        public async Task<ActionResult<TintaSolicitudDetalleDto>> GetTintaSolicitudDetalle(int id)
        {
            var solicitud = await TintaSolicitudDetalle.ObtenerAsync(_context, id);
            if (solicitud == null)
            {
                return NotFound(new { mensaje = $"No se encontró la solicitud con el id {id}" });
            }

            return Ok(solicitud);
        }

        // POST api/tintaSolicitud/post
        [HttpPost("post")]
        public async Task<IActionResult> PostTintaSolicitud(AddTintaSolicitudDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            var lineas = dto.lineas ?? new List<AddTintaSolicitudLineaDto>();
            var transiciones = dto.requerimientos ?? new List<TintaSolicitudTransicionDto>();

            if (TintaHelper.Limpiar(dto.motivo)?.Length > MaxMotivo)
            {
                errores.Add($"motivo no puede exceder {MaxMotivo} caracteres");
            }

            var estadosSolicitud = await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteSolicitud);
            if (dto.idEstado is not int idEstado)
            {
                errores.Add("idEstado es requerido");
            }
            else if (!estadosSolicitud.Contains(idEstado))
            {
                errores.Add($"idEstado {idEstado} no es un estado de solicitud a bodega");
            }

            // Líneas: al menos una, cantidad > 0 en la unidad de SAP, base activa y sin repetir (SOLICITUD_BASE_TINTA_SOLICITUD_LINEA_UQ)
            if (lineas.Count == 0)
            {
                errores.Add("lineas debe tener al menos un elemento");
            }
            for (var i = 0; i < lineas.Count; i++)
            {
                var l = lineas[i];
                var campo = $"lineas[{i}]";
                if (l?.idTintaBase == null) errores.Add($"{campo}.idTintaBase es requerido");
                if (l?.cantidadSolicitada is not decimal cantidad || cantidad <= 0 || cantidad >= MaxCantidad) errores.Add($"{campo}.cantidadSolicitada debe ser mayor a 0");
            }
            var idsBase = lineas.Select(l => l?.idTintaBase).OfType<int>().ToList();
            foreach (var repetida in idsBase.GroupBy(b => b).Where(g => g.Count() > 1))
            {
                errores.Add($"lineas: la tinta base {repetida.Key} está repetida");
            }
            var basesActivas = (await _context.tintaBase.Where(b => idsBase.Contains(b.idTintaBase) && b.activo).Select(b => b.idTintaBase).ToListAsync()).ToHashSet();
            errores.AddRange(idsBase.Distinct().Where(b => !basesActivas.Contains(b)).Select(b => $"lineas: la tinta base {b} no existe o está inactiva"));

            // Requerimientos: al menos uno, sin repetir, cada uno con estado esperado y eventos
            if (transiciones.Count == 0)
            {
                errores.Add("requerimientos debe tener al menos un elemento");
            }
            await ValidarTransicionesAsync(transiciones, errores);

            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Bloquea los requerimientos en orden de id (evita interbloqueos entre solicitudes) y revisa su estado
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var (requerimientos, rechazo) = await BloquearTransicionesAsync(transiciones);
            if (rechazo != null)
            {
                return rechazo;
            }

            // 3. Solicitud con código SOL-####, líneas, relación con los requerimientos y transiciones
            var ahora = DateTime.Now;
            var solicitud = new tintaSolicitud
            {
                codigo = await SiguienteCodigoAsync(),
                motivo = TintaHelper.Limpiar(dto.motivo),
                solicitadoPor = usuario,
                fechaSolicitud = ahora,
                idEstado = dto.idEstado!.Value,
                tipoReporte = TintaEstados.TipoReporteSolicitud,
                cancelado = false,
                archivado = false,
                registradoPor = usuario,
                fechaRegistro = ahora
            };
            foreach (var l in lineas)
            {
                solicitud.tintaSolicitudLinea.Add(new tintaSolicitudLinea
                {
                    idTintaBase = l.idTintaBase!.Value,
                    cantidadSolicitada = l.cantidadSolicitada!.Value,
                    enCompras = false,
                    registradoPor = usuario,
                    fechaRegistro = ahora
                });
            }
            foreach (var requerimiento in requerimientos.Values)
            {
                solicitud.idRequerimiento.Add(requerimiento);
            }
            _context.tintaSolicitud.Add(solicitud);

            AplicarTransiciones(transiciones, requerimientos!, usuario, ahora);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return StatusCode(StatusCodes.Status201Created, new { idSolicitud = solicitud.idSolicitud, codigo = solicitud.codigo, message = "Solicitud creada." });
        }

        // PUT api/tintaSolicitud/put/88
        [HttpPut("put/{id:int}")]
        public async Task<ActionResult<TintaSolicitudDetalleDto>> PutTintaSolicitud(int id, UpdateTintaSolicitudDto dto)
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
            if (!await _context.tintaSolicitud.AnyAsync(s => s.idSolicitud == id))
            {
                return NotFound(new { mensaje = $"No se encontró la solicitud con el id {id}" });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            var transiciones = dto.requerimientos ?? new List<TintaSolicitudTransicionDto>();

            if (TintaHelper.Limpiar(dto.motivo)?.Length > MaxMotivo)
            {
                errores.Add($"motivo no puede exceder {MaxMotivo} caracteres");
            }
            if (dto.idEstadoNuevo is int idEstadoNuevo
                && !(await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteSolicitud)).Contains(idEstadoNuevo))
            {
                errores.Add($"idEstadoNuevo {idEstadoNuevo} no es un estado de solicitud a bodega");
            }

            // Los requerimientos que se mueven deben estar ligados a la solicitud
            await ValidarTransicionesAsync(transiciones, errores);
            var idsEnviados = transiciones.Select(t => t?.idRequerimiento).OfType<int>().Distinct().ToList();
            var ligados = (await _context.tintaSolicitud
                .Where(s => s.idSolicitud == id)
                .SelectMany(s => s.idRequerimiento.Select(r => r.idRequerimiento))
                .ToListAsync()).ToHashSet();
            errores.AddRange(idsEnviados.Where(r => !ligados.Contains(r)).Select(r => $"requerimientos: el requerimiento {r} no está ligado a esta solicitud"));

            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Bloqueos: requerimientos (en orden de id) y después la solicitud, el mismo orden que el alta
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var (requerimientos, rechazo) = await BloquearTransicionesAsync(transiciones);
            if (rechazo != null)
            {
                return rechazo;
            }

            var solicitud = await TintaHelper.BloquearSolicitudAsync(_context, id);
            if (solicitud!.archivado && dto.archivado != false)
            {
                return Conflict(new { mensaje = "La solicitud está archivada; para modificarla primero se debe desarchivar (archivado: false)" });
            }
            if (solicitud.idEstado != idEstadoEsperado)
            {
                return Conflict(new
                {
                    mensaje = "La solicitud cambió de estado; actualice e intente de nuevo",
                    idEstadoActual = solicitud.idEstado
                });
            }

            // 3. Solicitud, bajas lógicas y transiciones de los requerimientos
            var ahora = DateTime.Now;
            if (dto.idEstadoNuevo is int estadoNuevo)
            {
                solicitud.idEstado = estadoNuevo;
            }
            solicitud.motivo = TintaHelper.Limpiar(dto.motivo);
            if (dto.cancelado is bool cancelado)
            {
                solicitud.cancelado = cancelado;
            }
            if (dto.archivado is bool archivado)
            {
                solicitud.archivado = archivado;
            }
            solicitud.actualizadoPor = usuario;
            solicitud.fechaActualizacion = ahora;

            AplicarTransiciones(transiciones, requerimientos!, usuario, ahora);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaSolicitudDetalle.ObtenerAsync(_context, id));
        }

        // Valida las transiciones de requerimientos ligadas a una solicitud: sin repetir, con estado esperado y eventos
        private async Task ValidarTransicionesAsync(List<TintaSolicitudTransicionDto> transiciones, List<string> errores)
        {
            var estadosRequerimiento = await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteRequerimiento);
            for (var i = 0; i < transiciones.Count; i++)
            {
                var t = transiciones[i];
                var campo = $"requerimientos[{i}]";
                if (t == null)
                {
                    errores.Add($"{campo} viene vacío");
                    continue;
                }
                if (t.idRequerimiento == null) errores.Add($"{campo}.idRequerimiento es requerido");
                if (t.idEstadoEsperado == null) errores.Add($"{campo}.idEstadoEsperado es requerido");
                TintaHelper.ValidarEstadoNuevo(t.idEstadoNuevo, estadosRequerimiento, $"{campo}.idEstadoNuevo", errores);
                if (t.idEstadoNuevo != null && t.idEstadoPrevio is int previo && !estadosRequerimiento.Contains(previo))
                {
                    errores.Add($"{campo}.idEstadoPrevio {previo} no es un estado de requerimiento de tinta");
                }
                var eventos = t.eventos ?? new List<TintaRequerimientoEventoDto>();
                if (eventos.Count == 0)
                {
                    errores.Add($"{campo}.eventos debe tener al menos un elemento");
                }
                if (t.idRequerimiento is int idReq)
                {
                    var erroresEventos = new List<string>();
                    await TintaHelper.ValidarEventosAsync(_context, eventos, idReq, estadosRequerimiento, erroresEventos);
                    errores.AddRange(erroresEventos.Select(e => $"{campo}.{e}"));
                }
            }
            foreach (var repetido in transiciones.Select(t => t?.idRequerimiento).OfType<int>().GroupBy(r => r).Where(g => g.Count() > 1))
            {
                errores.Add($"requerimientos: el requerimiento {repetido.Key} está repetido");
            }
        }

        // Bloquea los requerimientos en orden de id (evita interbloqueos entre solicitudes) y revisa existencia, archivado y estado
        private async Task<(Dictionary<int, tintaRequerimiento>? requerimientos, ActionResult? rechazo)> BloquearTransicionesAsync(
            List<TintaSolicitudTransicionDto> transiciones)
        {
            var requerimientos = new Dictionary<int, tintaRequerimiento>();
            foreach (var t in transiciones.OrderBy(t => t.idRequerimiento))
            {
                var idReq = t.idRequerimiento!.Value;
                var requerimiento = await TintaHelper.BloquearRequerimientoAsync(_context, idReq);
                if (requerimiento == null)
                {
                    return (null, NotFound(new { mensaje = $"No se encontró el requerimiento con el id {idReq}" }));
                }
                if (requerimiento.archivado)
                {
                    return (null, Conflict(new { mensaje = $"El requerimiento {idReq} está archivado", idRequerimiento = idReq }));
                }
                if (requerimiento.idEstado != t.idEstadoEsperado)
                {
                    return (null, Conflict(new
                    {
                        mensaje = $"El requerimiento {idReq} cambió de estado; actualice e intente de nuevo",
                        idRequerimiento = idReq,
                        idEstadoActual = requerimiento.idEstado
                    }));
                }
                requerimientos[idReq] = requerimiento;
            }
            return (requerimientos, null);
        }

        // Estado nuevo, estado previo (tal como llega cuando hay estado nuevo) y eventos de cada requerimiento
        private void AplicarTransiciones(List<TintaSolicitudTransicionDto> transiciones, Dictionary<int, tintaRequerimiento> requerimientos,
            string usuario, DateTime ahora)
        {
            foreach (var t in transiciones)
            {
                var requerimiento = requerimientos[t.idRequerimiento!.Value];
                if (t.idEstadoNuevo != null)
                {
                    requerimiento.idEstadoPrevio = t.idEstadoPrevio;
                }
                TintaHelper.RegistrarTransicion(_context, requerimiento, t.idEstadoNuevo, t.eventos!, usuario, ahora);
            }
        }

        // Siguiente código SOL-####; bloquea las solicitudes para que dos altas no tomen el mismo
        private async Task<string> SiguienteCodigoAsync()
        {
            var codigos = await _context.tintaSolicitud
                .FromSqlInterpolated($"SELECT * FROM tintaSolicitud WITH (UPDLOCK, HOLDLOCK) WHERE codigo LIKE {PrefijoSolicitud + "%"}")
                .Select(s => s.codigo)
                .ToListAsync();
            var siguiente = codigos
                .Select(c => int.TryParse(c[PrefijoSolicitud.Length..], out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max() + 1;
            return $"{PrefijoSolicitud}{siguiente:D4}";
        }
    }
}
