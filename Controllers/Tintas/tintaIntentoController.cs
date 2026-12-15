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
            if (dto.intento is not { } intento)
            {
                return BadRequest(new { mensaje = "intento es requerido" });
            }

            // 1. Validaciones que no dependen del estado actual del requerimiento
            var errores = new List<string>();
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
            foreach (var idTintaBase in idsBase.Distinct().Where(id => !basesActivas.Contains(id)))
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

            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = "Hay datos inválidos en la solicitud", errores });
            }

            // 2. Con la fila del requerimiento bloqueada: estado esperado, archivado y versión base
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            var requerimiento = await TintaHelper.BloquearRequerimientoAsync(_context, idRequerimiento);
            if (requerimiento == null)
            {
                return NotFound(new { mensaje = $"No se encontró el requerimiento con el id {idRequerimiento}" });
            }
            if (requerimiento.archivado)
            {
                return Conflict(new { mensaje = "El requerimiento está archivado" });
            }
            if (requerimiento.idEstado != idEstadoEsperado)
            {
                return Conflict(new
                {
                    mensaje = "El requerimiento cambió de estado; actualice e intente de nuevo",
                    idEstadoActual = requerimiento.idEstado
                });
            }

            if (intento.idRecetaVersionBase is int idRecetaVersionBase)
            {
                var colorReceta = await _context.tintaRecetaVersion
                    .Where(v => v.idRecetaVersion == idRecetaVersionBase)
                    .Select(v => (int?)v.idRecetaNavigation.idColor)
                    .FirstOrDefaultAsync();
                if (colorReceta == null)
                {
                    return BadRequest(new { mensaje = "Hay datos inválidos en la solicitud", errores = new[] { $"intento.idRecetaVersionBase {idRecetaVersionBase} no existe" } });
                }
                if (colorReceta != requerimiento.idColor)
                {
                    return BadRequest(new { mensaje = "Hay datos inválidos en la solicitud", errores = new[] { $"intento.idRecetaVersionBase {idRecetaVersionBase} es de otro color" } });
                }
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
                tipoIntento = tipoIntento!,
                idRecetaVersionBase = intento.idRecetaVersionBase,
                idMaterial = idMaterial!,
                idReferencia = intento.idReferencia,
                formulador = formulador!,
                cieL = intento.cieL,
                cieA = intento.cieA,
                cieB = intento.cieB,
                deltaE = intento.deltaE,
                densidad = intento.densidad,
                blancura = intento.blancura,
                justificacion = TintaHelper.Limpiar(intento.justificacion),
                observaciones = TintaHelper.Limpiar(intento.observaciones),
                idEstado = intento.idEstado!.Value,
                tipoReporte = TintaEstados.TipoReporteIntento,
                registradoPor = usuario,
                fechaRegistro = ahora
            };
            foreach (var componente in componentes)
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

            // 4. Requerimiento y eventos; los eventos sin idIntento quedan ligados al intento nuevo
            if (dto.idEstadoRequerimientoNuevo is int estadoNuevo)
            {
                requerimiento.idEstado = estadoNuevo;
            }
            requerimiento.actualizadoPor = usuario;
            requerimiento.fechaActualizacion = ahora;

            foreach (var evento in eventos)
            {
                var registro = TintaHelper.CrearEvento(idRequerimiento, evento, usuario, ahora);
                registro.idIntento ??= nuevo.idIntento;
                _context.bitacoraRequerimientoTinta.Add(registro);
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(await TintaRequerimientoDetalle.ObtenerAsync(_context, idRequerimiento));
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
