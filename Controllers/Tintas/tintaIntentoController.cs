using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaIntentoController : ControllerBase
    {
        private const string TipoFormulacion = "Formulación";
        private const string TipoVerificacion = "Verificación";
        private const int MaxIdMaterial = 25;
        private const int MaxTexto = 500;
        private const string MensajeDatosInvalidos = "Hay datos inválidos en la solicitud";
        private const int MaxNotaVersion = 300;
        private const string ResultadoConforme = "Conforme";
        private const string ResultadoNoConforme = "No conforme";
        private const string AccionNueva = "nueva";
        private const string AccionVersion = "version";
        private const string AccionVerificada = "verificada";
        private const string PrefijoReceta = "RC-";

        private readonly base_nuevaContext _context;

        public tintaIntentoController(base_nuevaContext context)
        {
            _context = context;
        }

        // POST api/tintaIntento/post
        [HttpPost("post")]
        public async Task<ActionResult<TintaRequerimientoDetalleDto>> PostTintaIntento(AddTintaIntentoDto dto)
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
            if (dto.intento == null)
            {
                return BadRequest(new { mensaje = "intento es requerido" });
            }

            // 1. Validaciones que no dependen del estado actual del requerimiento
            var errores = new List<string>();
            var datos = await ValidarAsync(dto, idRequerimiento, errores);
            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Con la fila del requerimiento bloqueada: estado esperado, archivado y versión base
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var (requerimiento, rechazo) = await BloquearYValidarRequerimientoAsync(idRequerimiento, idEstadoEsperado, dto.intento.idRecetaVersionBase);
            if (rechazo != null)
            {
                return rechazo;
            }

            // 3. Intento con número correlativo (el bloqueo evita que dos intentos tomen el mismo número)
            var ahora = DateTime.Now;
            var numero = (await _context.tintaIntento
                .Where(i => i.idRequerimiento == idRequerimiento)
                .MaxAsync(i => (int?)i.numero) ?? 0) + 1;

            var nuevo = new tintaIntento
            {
                idRequerimiento = idRequerimiento,
                numero = numero,
                tipoReporte = TintaEstados.TipoReporteIntento,
                registradoPor = usuario,
                fechaRegistro = ahora
            };
            AsignarDatos(nuevo, dto.intento, datos);
            foreach (var componente in datos.componentes)
            {
                nuevo.tintaIntentoComponente.Add(new tintaIntentoComponente
                {
                    idTintaBase = componente.idTintaBase!.Value,
                    gramosBase = componente.gramosBase!.Value,
                    registradoPor = usuario,
                    fechaRegistro = ahora
                });
            }
            _context.tintaIntento.Add(nuevo);
            await _context.SaveChangesAsync();

            // 4. Requerimiento y eventos
            ActualizarRequerimiento(requerimiento!, dto.idEstadoRequerimientoNuevo, datos.eventos, nuevo.idIntento, usuario, ahora);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaRequerimientoDetalle.ObtenerAsync(_context, idRequerimiento));
        }

        // PUT api/tintaIntento/put/230
        [HttpPut("put/{id:int}")]
        public async Task<ActionResult<TintaRequerimientoDetalleDto>> PutTintaIntento(int id, UpdateTintaIntentoDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }
            if (dto.idEstadoEsperado is not int idEstadoIntentoEsperado)
            {
                return BadRequest(new { mensaje = "idEstadoEsperado es requerido" });
            }
            if (dto.idEstadoRequerimientoEsperado is not int idEstadoEsperado)
            {
                return BadRequest(new { mensaje = "idEstadoRequerimientoEsperado es requerido" });
            }
            if (dto.intento == null)
            {
                return BadRequest(new { mensaje = "intento es requerido" });
            }

            // El requerimiento sale del intento; si el cuerpo trae otro, la solicitud está mal armada
            var idRequerimiento = await _context.tintaIntento
                .Where(i => i.idIntento == id)
                .Select(i => (int?)i.idRequerimiento)
                .FirstOrDefaultAsync();
            if (idRequerimiento == null)
            {
                return NotFound(new { mensaje = $"No se encontró el intento con el id {id}" });
            }
            if (dto.idRequerimiento is int idEnviado && idEnviado != idRequerimiento)
            {
                return BadRequest(new { mensaje = $"El intento {id} no es del requerimiento {idEnviado}" });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            var datos = await ValidarAsync(dto, idRequerimiento.Value, errores);
            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Con la fila del requerimiento bloqueada (mismo orden de bloqueo que el alta)
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var (requerimiento, rechazo) = await BloquearYValidarRequerimientoAsync(idRequerimiento.Value, idEstadoEsperado, dto.intento.idRecetaVersionBase);
            if (rechazo != null)
            {
                return rechazo;
            }

            var intento = await _context.tintaIntento
                .Include(i => i.tintaIntentoComponente)
                .FirstAsync(i => i.idIntento == id);

            // Solo se edita o envía un borrador
            if (intento.idEstado != idEstadoIntentoEsperado || intento.idEstado != TintaEstados.IntentoBorrador)
            {
                return Conflict(new
                {
                    mensaje = "El intento ya no está en Borrador; actualice e intente de nuevo",
                    idEstadoActual = intento.idEstado
                });
            }

            // 3. Datos del intento y componentes (se reemplazan completos)
            var ahora = DateTime.Now;
            AsignarDatos(intento, dto.intento, datos);
            intento.actualizadoPor = usuario;
            intento.fechaActualizacion = ahora;

            // Se actualizan en su lugar los que se repiten para no chocar con INTENTO_BASE_TINTA_INTENTO_COMPONENTE_UQ
            var nuevos = datos.componentes.ToDictionary(c => c.idTintaBase!.Value, c => c.gramosBase!.Value);
            foreach (var existente in intento.tintaIntentoComponente.ToList())
            {
                if (nuevos.Remove(existente.idTintaBase, out var gramos))
                {
                    existente.gramosBase = gramos;
                }
                else
                {
                    _context.tintaIntentoComponente.Remove(existente);
                }
            }
            foreach (var (idTintaBase, gramos) in nuevos)
            {
                intento.tintaIntentoComponente.Add(new tintaIntentoComponente
                {
                    idTintaBase = idTintaBase,
                    gramosBase = gramos,
                    registradoPor = usuario,
                    fechaRegistro = ahora
                });
            }

            // 4. Requerimiento y eventos
            ActualizarRequerimiento(requerimiento!, dto.idEstadoRequerimientoNuevo, datos.eventos, id, usuario, ahora);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaRequerimientoDetalle.ObtenerAsync(_context, idRequerimiento.Value));
        }

        // PUT api/tintaIntento/put/230/evaluacion
        [HttpPut("put/{id:int}/evaluacion")]
        public async Task<ActionResult<TintaRequerimientoDetalleDto>> EvaluarTintaIntento(int id, EvaluarTintaIntentoDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }
            if (dto.idEstadoEsperado is not int idEstadoIntentoEsperado)
            {
                return BadRequest(new { mensaje = "idEstadoEsperado es requerido" });
            }
            if (dto.idEstadoRequerimientoEsperado is not int idEstadoEsperado)
            {
                return BadRequest(new { mensaje = "idEstadoRequerimientoEsperado es requerido" });
            }

            var idRequerimiento = await _context.tintaIntento
                .Where(i => i.idIntento == id)
                .Select(i => (int?)i.idRequerimiento)
                .FirstOrDefaultAsync();
            if (idRequerimiento == null)
            {
                return NotFound(new { mensaje = $"No se encontró el intento con el id {id}" });
            }

            // 1. Validaciones que no dependen del estado actual
            var errores = new List<string>();
            var eventos = dto.eventos ?? new List<TintaRequerimientoEventoDto>();
            var aprobado = dto.idEstado == TintaEstados.IntentoAprobado;
            var rechazado = dto.idEstado == TintaEstados.IntentoRechazado;
            if (!aprobado && !rechazado)
            {
                errores.Add("idEstado debe ser 50 (Aprobado) o 51 (Rechazado)");
            }

            var resultadoVisual = NormalizarResultadoVisual(dto.resultadoVisual);
            if (resultadoVisual == null)
            {
                errores.Add("resultadoVisual debe ser Conforme o No conforme");
            }
            if (TintaHelper.Limpiar(dto.comentarioEvaluacion)?.Length > MaxTexto) errores.Add($"comentarioEvaluacion no puede exceder {MaxTexto} caracteres");
            if (TintaHelper.Limpiar(dto.justificacion)?.Length > MaxTexto) errores.Add($"justificacion no puede exceder {MaxTexto} caracteres");

            var accion = NormalizarAccion(dto.planReceta?.accion);
            if (rechazado)
            {
                if (dto.idMotivoRechazo is not int idMotivo)
                {
                    errores.Add("idMotivoRechazo es requerido al rechazar");
                }
                else if (!await _context.tintaMotivoRechazo.AnyAsync(m => m.idMotivoRechazo == idMotivo && m.activo))
                {
                    errores.Add($"idMotivoRechazo {idMotivo} no existe o está inactivo");
                }
                if (dto.planReceta != null)
                {
                    errores.Add("planReceta debe ser null al rechazar");
                }
            }
            if (aprobado)
            {
                if (dto.idMotivoRechazo != null)
                {
                    errores.Add("idMotivoRechazo debe ser null al aprobar");
                }
                if (accion == null)
                {
                    errores.Add("planReceta.accion debe ser nueva, version o verificada al aprobar");
                }
                if (TintaHelper.Limpiar(dto.planReceta?.nota)?.Length > MaxNotaVersion)
                {
                    errores.Add($"planReceta.nota no puede exceder {MaxNotaVersion} caracteres");
                }
            }

            var estadosRequerimiento = await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteRequerimiento);
            if (dto.idEstadoRequerimientoNuevo is int idEstadoNuevo
                && (idEstadoNuevo == TintaEstados.RequerimientoCerrada || !estadosRequerimiento.Contains(idEstadoNuevo)))
            {
                errores.Add($"idEstadoRequerimientoNuevo {idEstadoNuevo} no es un estado válido para esta acción");
            }
            await TintaHelper.ValidarEventosAsync(_context, eventos, idRequerimiento.Value, estadosRequerimiento, errores);

            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = MensajeDatosInvalidos, errores });
            }

            // 2. Bloqueos: requerimiento (mismo orden que alta y edición) y luego el intento
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var (requerimiento, rechazo) = await BloquearYValidarRequerimientoAsync(idRequerimiento.Value, idEstadoEsperado, null);
            if (rechazo != null)
            {
                return rechazo;
            }

            var intento = await _context.tintaIntento
                .Include(i => i.tintaIntentoComponente)
                .FirstAsync(i => i.idIntento == id);
            if (intento.idEstado != idEstadoIntentoEsperado || intento.idEstado != TintaEstados.IntentoEnviado)
            {
                return Conflict(new
                {
                    mensaje = "El intento ya no está en Enviado; actualice e intente de nuevo",
                    idEstadoActual = intento.idEstado
                });
            }

            // 3. Receta o versión resultante (solo al aprobar)
            var ahora = DateTime.Now;
            int? idRecetaVersionResultante = null;
            if (aprobado)
            {
                var (idVersion, error) = await AplicarPlanRecetaAsync(accion!, intento, requerimiento!, TintaHelper.Limpiar(dto.planReceta!.nota), usuario, ahora);
                if (error != null)
                {
                    return error;
                }
                idRecetaVersionResultante = idVersion;
            }

            // 4. Evaluación del intento
            intento.idEstado = dto.idEstado!.Value;
            intento.evaluadoPor = usuario;
            intento.fechaEvaluacion = ahora;
            intento.resultadoVisual = resultadoVisual;
            intento.idMotivoRechazo = rechazado ? dto.idMotivoRechazo : null;
            intento.comentarioEvaluacion = TintaHelper.Limpiar(dto.comentarioEvaluacion);
            if (TintaHelper.Limpiar(dto.justificacion) is string justificacion)
            {
                intento.justificacion = justificacion;
            }
            intento.actualizadoPor = usuario;
            intento.fechaActualizacion = ahora;

            // 5. Requerimiento (versión resultante y estado) y eventos ligados al intento
            if (idRecetaVersionResultante != null)
            {
                requerimiento!.idRecetaVersion = idRecetaVersionResultante;
            }
            ActualizarRequerimiento(requerimiento!, dto.idEstadoRequerimientoNuevo, eventos, id, usuario, ahora);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaRequerimientoDetalle.ObtenerAsync(_context, idRequerimiento.Value));
        }

        // Crea la receta o la versión que indica el plan, o toma la versión verificada.
        // Devuelve el id de la versión resultante o la respuesta de rechazo
        private async Task<(int? idVersion, ActionResult? error)> AplicarPlanRecetaAsync(
            string accion, tintaIntento intento, tintaRequerimiento requerimiento, string? nota, string usuario, DateTime ahora)
        {
            if (accion == AccionVerificada)
            {
                if (intento.idRecetaVersionBase == null)
                {
                    return (null, BadRequest(new { mensaje = MensajeDatosInvalidos, errores = new[] { "planReceta.accion verificada requiere un intento de verificación con idRecetaVersionBase" } }));
                }
                return (intento.idRecetaVersionBase, null);
            }

            if (intento.tintaIntentoComponente.Count == 0)
            {
                return (null, BadRequest(new { mensaje = MensajeDatosInvalidos, errores = new[] { "El intento no tiene componentes para crear la receta o versión" } }));
            }

            tintaReceta receta;
            int numero;
            if (accion == AccionNueva)
            {
                // Bloquea las recetas para calcular el correlativo RC- sin que otro alta tome el mismo código
                var recetas = await _context.tintaReceta
                    .FromSqlRaw("SELECT * FROM tintaReceta WITH (UPDLOCK, HOLDLOCK)")
                    .AsNoTracking()
                    .Select(r => new { r.codigo, r.idColor })
                    .ToListAsync();
                if (recetas.Any(r => r.idColor == requerimiento.idColor))
                {
                    return (null, Conflict(new { mensaje = "El color ya tiene receta; para agregar una versión use la acción version" }));
                }

                var siguiente = recetas
                    .Select(r => r.codigo.StartsWith(PrefijoReceta) && int.TryParse(r.codigo[PrefijoReceta.Length..], out var n) ? n : 0)
                    .DefaultIfEmpty(0)
                    .Max() + 1;

                receta = new tintaReceta
                {
                    codigo = $"{PrefijoReceta}{siguiente:D4}",
                    idColor = requerimiento.idColor,
                    activa = true,
                    registradoPor = usuario,
                    fechaRegistro = ahora
                };
                _context.tintaReceta.Add(receta);
                numero = 1;
            }
            else
            {
                // version: bloquea la receta del color para numerar y desactivar las versiones anteriores
                var recetaExistente = await _context.tintaReceta
                    .FromSqlInterpolated($"SELECT * FROM tintaReceta WITH (UPDLOCK, HOLDLOCK) WHERE idColor = {requerimiento.idColor}")
                    .FirstOrDefaultAsync();
                if (recetaExistente == null)
                {
                    return (null, Conflict(new { mensaje = "El color todavía no tiene receta; use la acción nueva" }));
                }
                receta = recetaExistente;

                var versiones = await _context.tintaRecetaVersion.Where(v => v.idReceta == receta.idReceta).ToListAsync();
                foreach (var anterior in versiones.Where(v => v.activa))
                {
                    anterior.activa = false;
                }
                numero = versiones.Select(v => v.numero).DefaultIfEmpty(0).Max() + 1;
                receta.actualizadoPor = usuario;
                receta.fechaActualizacion = ahora;
            }

            // Versión con el material, el LAB y los componentes del intento
            var version = new tintaRecetaVersion
            {
                idRecetaNavigation = receta,
                numero = numero,
                idMaterial = intento.idMaterial,
                idIntento = intento.idIntento,
                cieL = intento.cieL,
                cieA = intento.cieA,
                cieB = intento.cieB,
                nota = nota,
                activa = true,
                registradoPor = usuario,
                fechaRegistro = ahora
            };
            foreach (var componente in intento.tintaIntentoComponente)
            {
                version.tintaRecetaComponente.Add(new tintaRecetaComponente
                {
                    idTintaBase = componente.idTintaBase,
                    gramosBase = componente.gramosBase
                });
            }
            _context.tintaRecetaVersion.Add(version);
            await _context.SaveChangesAsync();

            return (version.idRecetaVersion, null);
        }

        private static string? NormalizarResultadoVisual(string? valor) =>
            TintaHelper.Limpiar(valor)?.ToLowerInvariant() switch
            {
                "conforme" => ResultadoConforme,
                "no conforme" => ResultadoNoConforme,
                _ => null
            };

        private static string? NormalizarAccion(string? valor) =>
            TintaHelper.Limpiar(valor)?.ToLowerInvariant().Replace('ó', 'o') switch
            {
                "nueva" => AccionNueva,
                "version" => AccionVersion,
                "verificada" => AccionVerificada,
                _ => null
            };

        // Valores ya validados y normalizados del cuerpo
        private sealed record IntentoValidado(
            string tipoIntento,
            string idMaterial,
            string formulador,
            List<TintaIntentoComponenteDatosDto> componentes,
            List<TintaRequerimientoEventoDto> eventos);

        // Validaciones comunes de T21 y T22 que no dependen del estado actual; agrega los problemas a errores
        private async Task<IntentoValidado> ValidarAsync(AddTintaIntentoDto dto, int idRequerimiento, List<string> errores)
        {
            var intento = dto.intento!;
            var eventos = dto.eventos ?? new List<TintaRequerimientoEventoDto>();
            var componentes = intento.componentes ?? new List<TintaIntentoComponenteDatosDto>();

            var tipoIntento = NormalizarTipo(intento.tipoIntento);
            if (tipoIntento == null)
            {
                errores.Add("intento.tipoIntento debe ser Formulación o Verificación");
            }
            else if (tipoIntento == TipoVerificacion && intento.idRecetaVersionBase == null)
            {
                errores.Add("intento.idRecetaVersionBase es requerido en una verificación");
            }

            var idMaterial = TintaHelper.Limpiar(intento.idMaterial);
            if (idMaterial == null)
            {
                errores.Add("intento.idMaterial es requerido");
            }
            else if (idMaterial.Length > MaxIdMaterial || !await _context.material.AnyAsync(m => m.idMaterial == idMaterial))
            {
                errores.Add($"intento.idMaterial {idMaterial} no existe");
            }

            var formulador = TintaHelper.Limpiar(intento.formulador);
            if (formulador == null)
            {
                errores.Add("intento.formulador es requerido");
            }
            else if (await TintaHelper.ObtenerUsuarioActivoAsync(_context, formulador) == null)
            {
                errores.Add($"intento.formulador {formulador} no existe o está inactivo");
            }

            if (intento.idReferencia is int idReferencia
                && !await _context.tintaReferencia.AnyAsync(r => r.idReferencia == idReferencia && r.activo))
            {
                errores.Add($"intento.idReferencia {idReferencia} no existe o está inactiva");
            }

            // Rangos de CK_TINTA_INTENTO_LAB y de las columnas numéricas
            if (intento.cieL is < 0 or > 100) errores.Add("intento.cieL debe estar entre 0 y 100");
            if (intento.cieA is < -128 or > 127) errores.Add("intento.cieA debe estar entre -128 y 127");
            if (intento.cieB is < -128 or > 127) errores.Add("intento.cieB debe estar entre -128 y 127");
            if (intento.deltaE is < 0 or >= 1000) errores.Add("intento.deltaE debe estar entre 0 y 999.999");
            if (intento.densidad is < 0 or >= 1000) errores.Add("intento.densidad debe estar entre 0 y 999.999");
            if (intento.blancura is < 0 or >= 10000) errores.Add("intento.blancura debe estar entre 0 y 9999.99");
            if (TintaHelper.Limpiar(intento.justificacion)?.Length > MaxTexto) errores.Add($"intento.justificacion no puede exceder {MaxTexto} caracteres");
            if (TintaHelper.Limpiar(intento.observaciones)?.Length > MaxTexto) errores.Add($"intento.observaciones no puede exceder {MaxTexto} caracteres");

            var enviado = intento.idEstado == TintaEstados.IntentoEnviado;
            if (intento.idEstado != TintaEstados.IntentoBorrador && !enviado)
            {
                errores.Add("intento.idEstado debe ser 48 (Borrador) o 49 (Enviado)");
            }

            // Componentes: un borrador puede ir sin componentes; un intento enviado necesita al menos uno
            if (enviado && componentes.Count == 0)
            {
                errores.Add("intento.componentes debe tener al menos un elemento al enviar el intento");
            }
            var idsBase = new List<int>();
            for (var i = 0; i < componentes.Count; i++)
            {
                var componente = componentes[i];
                var campo = $"intento.componentes[{i}]";
                if (componente?.idTintaBase is not int idTintaBase)
                {
                    errores.Add($"{campo}.idTintaBase es requerido");
                    continue;
                }
                if (idsBase.Contains(idTintaBase))
                {
                    errores.Add($"{campo}: la tinta base {idTintaBase} está repetida");
                }
                idsBase.Add(idTintaBase);
                if (componente.gramosBase is not decimal gramos || gramos <= 0 || gramos >= 1_000_000)
                {
                    errores.Add($"{campo}.gramosBase debe ser mayor a 0");
                }
            }
            var basesActivas = (await _context.tintaBase
                .AsNoTracking()
                .Where(b => idsBase.Contains(b.idTintaBase) && b.activo)
                .Select(b => b.idTintaBase)
                .ToListAsync()).ToHashSet();
            foreach (var idTintaBase in idsBase.Distinct().Where(idBase => !basesActivas.Contains(idBase)))
            {
                errores.Add($"intento.componentes: la tinta base {idTintaBase} no existe o está inactiva");
            }

            var estadosRequerimiento = await TintaHelper.ObtenerEstadosAsync(_context, TintaEstados.TipoReporteRequerimiento);
            if (dto.idEstadoRequerimientoNuevo is int idEstadoNuevo)
            {
                if (!enviado)
                {
                    errores.Add("idEstadoRequerimientoNuevo solo se usa cuando el intento se envía (idEstado 49)");
                }
                if (idEstadoNuevo == TintaEstados.RequerimientoCerrada || !estadosRequerimiento.Contains(idEstadoNuevo))
                {
                    errores.Add($"idEstadoRequerimientoNuevo {idEstadoNuevo} no es un estado válido para esta acción");
                }
                if (eventos.Count == 0)
                {
                    errores.Add("eventos debe tener al menos un elemento cuando cambia el estado del requerimiento");
                }
            }
            await TintaHelper.ValidarEventosAsync(_context, eventos, idRequerimiento, estadosRequerimiento, errores);

            return new IntentoValidado(tipoIntento ?? "", idMaterial ?? "", formulador ?? "", componentes, eventos);
        }

        // Bloquea el requerimiento y revisa existencia, archivado, estado esperado y versión base.
        // Devuelve el requerimiento con seguimiento o la respuesta de rechazo
        private async Task<(tintaRequerimiento? requerimiento, ActionResult? rechazo)> BloquearYValidarRequerimientoAsync(
            int idRequerimiento, int idEstadoEsperado, int? idRecetaVersionBase)
        {
            var requerimiento = await TintaHelper.BloquearRequerimientoAsync(_context, idRequerimiento);
            if (requerimiento == null)
            {
                return (null, NotFound(new { mensaje = $"No se encontró el requerimiento con el id {idRequerimiento}" }));
            }
            if (requerimiento.archivado)
            {
                return (null, Conflict(new { mensaje = "El requerimiento está archivado" }));
            }
            if (requerimiento.idEstado != idEstadoEsperado)
            {
                return (null, Conflict(new
                {
                    mensaje = "El requerimiento cambió de estado; actualice e intente de nuevo",
                    idEstadoActual = requerimiento.idEstado
                }));
            }

            // La versión base debe ser de la receta del mismo color que el requerimiento
            if (idRecetaVersionBase is int idVersion)
            {
                var colorReceta = await _context.tintaRecetaVersion
                    .Where(v => v.idRecetaVersion == idVersion)
                    .Select(v => (int?)v.idRecetaNavigation.idColor)
                    .FirstOrDefaultAsync();
                if (colorReceta == null)
                {
                    return (null, BadRequest(new { mensaje = MensajeDatosInvalidos, errores = new[] { $"intento.idRecetaVersionBase {idVersion} no existe" } }));
                }
                if (colorReceta != requerimiento.idColor)
                {
                    return (null, BadRequest(new { mensaje = MensajeDatosInvalidos, errores = new[] { $"intento.idRecetaVersionBase {idVersion} es de otro color" } }));
                }
            }

            return (requerimiento, null);
        }

        private static void AsignarDatos(tintaIntento destino, TintaIntentoDatosDto intento, IntentoValidado datos)
        {
            destino.tipoIntento = datos.tipoIntento;
            destino.idRecetaVersionBase = intento.idRecetaVersionBase;
            destino.idMaterial = datos.idMaterial;
            destino.idReferencia = intento.idReferencia;
            destino.formulador = datos.formulador;
            destino.cieL = intento.cieL;
            destino.cieA = intento.cieA;
            destino.cieB = intento.cieB;
            destino.deltaE = intento.deltaE;
            destino.densidad = intento.densidad;
            destino.blancura = intento.blancura;
            destino.justificacion = TintaHelper.Limpiar(intento.justificacion);
            destino.observaciones = TintaHelper.Limpiar(intento.observaciones);
            destino.idEstado = intento.idEstado!.Value;
        }

        // Estado nuevo del requerimiento (si viene) y eventos; los eventos sin idIntento quedan ligados al intento
        private void ActualizarRequerimiento(tintaRequerimiento requerimiento, int? idEstadoNuevo,
            List<TintaRequerimientoEventoDto> eventos, int idIntento, string usuario, DateTime ahora)
        {
            if (idEstadoNuevo is int estadoNuevo)
            {
                requerimiento.idEstado = estadoNuevo;
            }
            requerimiento.actualizadoPor = usuario;
            requerimiento.fechaActualizacion = ahora;

            foreach (var evento in eventos)
            {
                var registro = TintaHelper.CrearEvento(requerimiento.idRequerimiento, evento, usuario, ahora);
                registro.idIntento ??= idIntento;
                _context.bitacoraRequerimientoTinta.Add(registro);
            }
        }

        // Acepta el tipo sin importar mayúsculas o tilde y lo devuelve como lo exige CK_TINTA_INTENTO_TIPO
        private static string? NormalizarTipo(string? tipo)
        {
            var valor = TintaHelper.Limpiar(tipo)?.ToLowerInvariant().Replace('ó', 'o');
            return valor switch
            {
                "formulacion" => TipoFormulacion,
                "verificacion" => TipoVerificacion,
                _ => null
            };
        }
    }
}
