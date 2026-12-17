using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class tintaMovimientoController : ControllerBase
    {
        private const string TipoBase = "Base";
        private const string TipoLote = "Lote";
        private const string TipoSobrante = "Sobrante";
        private const int TamanoPorDefecto = 50;
        private const int TamanoMaximo = 200;

        private readonly base_nuevaContext _context;

        public tintaMovimientoController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/tintaMovimiento/get/filtros?tipoExistencia=Base&idExistencia=9&tipoMovimiento=Entrada&desde=2026-12-01&hasta=2026-12-15&pagina=1&tamano=50
        [HttpGet("get/filtros")]
        public async Task<ActionResult<TintaKardexDto>> GetKardex(
            [FromQuery] string? tipoExistencia,
            [FromQuery] int? idExistencia,
            [FromQuery] int? idRequerimiento,
            [FromQuery] List<string>? tipoMovimiento,
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = TamanoPorDefecto)
        {
            // 1. Validación de filtros
            var errores = new List<string>();
            var tipoItem = NormalizarTipoExistencia(tipoExistencia);
            if ((tipoExistencia == null) != (idExistencia == null))
            {
                errores.Add("tipoExistencia e idExistencia van juntos");
            }
            else if (tipoExistencia != null && tipoItem == null)
            {
                errores.Add("tipoExistencia debe ser Base, Lote o Sobrante");
            }

            var tipos = new List<string>();
            foreach (var tipo in tipoMovimiento ?? new List<string>())
            {
                var normalizado = TintaMovimientos.NormalizarTipo(tipo);
                if (normalizado == null)
                {
                    errores.Add($"tipoMovimiento {tipo} no es válido");
                }
                else
                {
                    tipos.Add(normalizado);
                }
            }

            if (pagina < 1) errores.Add("pagina debe ser 1 o mayor");
            if (tamano < 1 || tamano > TamanoMaximo) errores.Add($"tamano debe estar entre 1 y {TamanoMaximo}");
            if (desde != null && hasta != null && hasta < desde) errores.Add("hasta no puede ser anterior a desde");

            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = "Hay datos inválidos en la solicitud", errores });
            }

            // 2. Filtros
            var movimientos = _context.tintaMovimiento.AsNoTracking();
            if (tipoItem == TipoBase) movimientos = movimientos.Where(m => m.idTintaBase == idExistencia);
            if (tipoItem == TipoLote) movimientos = movimientos.Where(m => m.idLote == idExistencia);
            if (tipoItem == TipoSobrante) movimientos = movimientos.Where(m => m.idSobrante == idExistencia);
            if (idRequerimiento is int requerimiento) movimientos = movimientos.Where(m => m.idRequerimiento == requerimiento);
            if (tipos.Count > 0) movimientos = movimientos.Where(m => tipos.Contains(m.tipoMovimiento));
            if (desde is DateTime inicio) movimientos = movimientos.Where(m => m.fechaMovimiento >= inicio);
            if (hasta is DateTime fin)
            {
                // Una fecha sin hora incluye todo ese día
                var limite = fin.TimeOfDay == TimeSpan.Zero ? fin.AddDays(1) : fin.AddTicks(1);
                movimientos = movimientos.Where(m => m.fechaMovimiento < limite);
            }

            var total = await movimientos.CountAsync();
            var conSaldo = tipoItem != null;

            // 3. Página, del más reciente al más antiguo. El saldo es la suma acumulada en SQL de todos los movimientos
            // del ítem hasta este (fecha y luego id), así que no depende de los filtros de fecha ni de la página
            var items = await movimientos
                .OrderByDescending(m => m.fechaMovimiento)
                .ThenByDescending(m => m.idMovimiento)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(m => new TintaMovimientoKardexDto
                {
                    idMovimiento = m.idMovimiento,
                    tipoMovimiento = m.tipoMovimiento,
                    tipoExistencia = m.idTintaBase != null ? TipoBase : m.idLote != null ? TipoLote : m.idSobrante != null ? TipoSobrante : null,
                    idExistencia = m.idTintaBase ?? m.idLote ?? m.idSobrante,
                    codigoExistencia = m.idTintaBase != null ? m.idTintaBaseNavigation.itemCodeSap
                        : m.idLote != null ? m.idLoteNavigation.codigo
                        : m.idSobranteNavigation.codigo,
                    // Lotes y sobrantes no tienen descripción propia: se usa el color
                    descripcion = m.idTintaBase != null ? m.idTintaBaseNavigation.descripcion
                        : m.idLote != null ? m.idLoteNavigation.idRecetaVersionNavigation.idRecetaNavigation.idColorNavigation.codigo
                        : m.idSobranteNavigation.idColorNavigation.codigo,
                    cantidad = m.cantidad,
                    saldoGramos = !conSaldo ? null : _context.tintaMovimiento
                        .Where(s => (m.idTintaBase != null && s.idTintaBase == m.idTintaBase)
                                 || (m.idLote != null && s.idLote == m.idLote)
                                 || (m.idSobrante != null && s.idSobrante == m.idSobrante))
                        .Where(s => s.fechaMovimiento < m.fechaMovimiento
                                 || (s.fechaMovimiento == m.fechaMovimiento && s.idMovimiento <= m.idMovimiento))
                        .Sum(s => (decimal?)s.cantidad),
                    idRequerimiento = m.idRequerimiento,
                    oF = m.idRequerimiento == null ? null : m.idRequerimientoNavigation.oF,
                    // Documento vinculado: solicitud a bodega, entrega a máquina, lote del componente o de la devolución, o el propio lote
                    referencia = m.idEntregaBodega != null ? m.idEntregaBodegaNavigation.idLineaNavigation.idSolicitudNavigation.codigo
                        : m.idEntrega != null ? "Entrega " + m.idEntregaNavigation.numero
                        : m.idLoteComponente != null ? m.idLoteComponenteNavigation.idLoteNavigation.codigo
                        : m.idDevolucion != null ? m.idDevolucionNavigation.idLoteNavigation.codigo
                        : m.idLote != null ? m.idLoteNavigation.codigo
                        : null,
                    transferenciaSap = m.idEntregaBodega == null ? null : m.idEntregaBodegaNavigation.transferenciaSap,
                    idMotivoDesecho = m.idMotivoDesecho,
                    nombreMotivoDesecho = m.idMotivoDesechoNavigation.nombre,
                    motivo = m.motivo,
                    fechaMovimiento = m.fechaMovimiento,
                    registradoPor = m.registradoPor,
                    nombreRegistradoPor = m.registradoPorNavigation.nombres + " " + m.registradoPorNavigation.apellidos
                })
                .ToListAsync();

            return Ok(new TintaKardexDto { total = total, items = items });
        }

        // POST api/tintaMovimiento/post
        [HttpPost("post")]
        public async Task<IActionResult> PostTintaMovimiento(AddTintaMovimientoDto dto)
        {
            var usuario = await TintaHelper.ObtenerUsuarioActivoAsync(_context, dto.usuario);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = TintaHelper.MensajeUsuarioInvalido });
            }

            // Solo Ajuste e Inicial: los demás tipos nacen dentro de las acciones de requerimientos, sobrantes y solicitudes
            var errores = new List<string>();
            var tipo = TintaMovimientos.NormalizarTipo(dto.tipoMovimiento);
            if (tipo != null && tipo != TintaMovimientos.Ajuste && tipo != TintaMovimientos.Inicial)
            {
                errores.Add("tipoMovimiento debe ser Ajuste o Inicial");
            }

            // Mismas reglas que cualquier movimiento: un solo ítem existente, signo, motivo en Ajuste; sin referencias a filas nuevas
            var movimientos = new List<TintaMovimientoDto> { dto };
            var erroresMovimiento = new List<string>();
            await TintaMovimientos.ValidarAsync(_context, movimientos, new TintaMovimientos.Referencias(), erroresMovimiento);
            errores.AddRange(erroresMovimiento.Select(e => e.Replace("movimientos[0].", "").Replace("movimientos[0] ", "").Replace("movimientos: ", "")));
            if (errores.Count > 0)
            {
                return BadRequest(new { mensaje = "Hay datos inválidos en la solicitud", errores });
            }

            // Un ajuste negativo no puede dejar el ítem en negativo (se revisa con el saldo bloqueado)
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);

            var sinExistencia = await TintaMovimientos.VerificarExistenciaAsync(_context, movimientos);
            if (sinExistencia != null)
            {
                return Conflict(sinExistencia);
            }

            var registro = TintaMovimientos.Crear(dto, null, usuario, DateTime.Now, new TintaMovimientos.Destinos());
            _context.tintaMovimiento.Add(registro);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var mensaje = tipo == TintaMovimientos.Ajuste ? "Ajuste registrado." : "Carga inicial registrada.";
            return StatusCode(StatusCodes.Status201Created, new { idMovimiento = registro.idMovimiento, message = mensaje });
        }

        private static string? NormalizarTipoExistencia(string? valor) =>
            TintaHelper.Limpiar(valor)?.ToLowerInvariant() switch
            {
                "base" => TipoBase,
                "lote" => TipoLote,
                "sobrante" => TipoSobrante,
                _ => null
            };
    }
}
