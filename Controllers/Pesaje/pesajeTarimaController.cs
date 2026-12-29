using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Pesaje;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Pesaje
{
    // Sin [Authorize]: igual que las consultas, queda protegido por el apiKey y el operador llega en el cuerpo
    [Route("api/pesaje")]
    [ApiController]
    public class pesajeTarimaController : ControllerBase
    {
        private const string EstadoPesada = "Pesada";

        private static readonly string[] TiposUnidad = { "Tarima", "Bobina", "Paquete" };
        private static readonly string[] EstadosTransferenciaPesable = { "Pendiente", "Parcial" };
        // Mismos valores que el CHECK pesajeTarima_estado_CK
        private static readonly string[] EstadosTarima = { "Pesada", "Entregada", "Confirmada", "Con diferencia" };

        private const string EstadoEntregada = "Entregada";

        private const string TipoTransferenciaMaterial = "Material";
        private const string EstadoTransferenciaEntregado = "Entregado";

        private readonly base_nuevaContext _context;

        public pesajeTarimaController(base_nuevaContext context)
        {
            _context = context;
        }

        // POST api/pesaje/lotes/5/tarimas
        [HttpPost("lotes/{idLote}/tarimas")]
        public async Task<ActionResult<PesajeTarimaRegistradaDto>> PostTarima(int idLote, AddPesajeTarimaDto dto)
        {
            var usuario = await ObtenerUsuarioActivoAsync(dto.user);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = "user no existe o está inactivo" });
            }
            if (dto.idTransferencia is not int idTransferencia)
            {
                return BadRequest(new { mensaje = "idTransferencia es requerido" });
            }

            var tipoUnidad = TiposUnidad.FirstOrDefault(t => string.Equals(t, dto.tipoUnidad?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (tipoUnidad == null)
            {
                return BadRequest(new { mensaje = "tipoUnidad debe ser Tarima, Bobina o Paquete" });
            }
            if (dto.pesoBruto <= 0)
            {
                return BadRequest(new { mensaje = "pesoBruto debe ser mayor a 0" });
            }
            if (dto.tara < 0)
            {
                return BadRequest(new { mensaje = "tara no puede ser negativa" });
            }
            if (Math.Round(dto.pesoBruto - dto.tara, 2) != Math.Round(dto.pesoNeto, 2))
            {
                return BadRequest(new { mensaje = "pesoNeto debe ser igual a pesoBruto - tara" });
            }
            if (dto.pesoNeto <= 0)
            {
                return BadRequest(new { mensaje = "pesoNeto debe ser mayor a 0" });
            }

            // null o 0 = sin tipo de tara
            int? idTipoTara = dto.idTipoTara == 0 ? null : dto.idTipoTara;
            if (idTipoTara.HasValue)
            {
                var taraActiva = await _context.catalogoTara
                    .AnyAsync(t => t.idTipoTara == idTipoTara.Value && t.activo);
                if (!taraActiva)
                {
                    return BadRequest(new { mensaje = $"El tipo de tara {idTipoTara} no existe o está inactivo" });
                }
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            // Bloquea la fila del lote hasta el commit: dos tablets pesando el mismo lote se serializan aquí,
            // así el correlativo calculado abajo no se repite.
            var lote = await _context.lotePliego
                .FromSqlInterpolated($"SELECT * FROM lotePliego WITH (UPDLOCK, HOLDLOCK) WHERE idLote = {idLote}")
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (lote == null)
            {
                return NotFound(new { mensaje = $"No se encontró el lote con el id {idLote}" });
            }
            // Se valida contra la transferencia que se está pesando, no contra el estado del lote
            var transferencia = await ObtenerTransferenciaDelLoteAsync(idLote, idTransferencia);

            if (transferencia == null)
            {
                return NotFound(new { mensaje = $"La transferencia {idTransferencia} no existe o no es una transferencia de material del lote {idLote}" });
            }
            if (!EsTransferenciaPesable(transferencia))
            {
                return Conflict(new { mensaje = $"La transferencia {idTransferencia} está en estado '{transferencia.estado}', solo se puede pesar en Pendiente o Parcial" });
            }

            // Incluye canceladas para que un correlativo/viñeta nunca se reutilice
            var correlativo = (await _context.pesajeTarima
                .Where(p => p.idLote == idLote)
                .MaxAsync(p => (int?)p.correlativo) ?? 0) + 1;

            var tarima = new pesajeTarima
            {
                idLote = idLote,
                correlativo = correlativo,
                tipoUnidad = tipoUnidad,
                pesoBruto = dto.pesoBruto,
                tara = dto.tara,
                pesoNeto = dto.pesoNeto,
                idTipoTara = idTipoTara,
                manual = dto.manual,
                gramaje = dto.gramaje,
                conteoEstimado = dto.conteoEstimado,
                codigoVineta = $"PZ-{idLote}-{correlativo:D2}",
                reimpresiones = 0,
                pesadoPor = usuario,
                fechaPesaje = DateTime.Now,
                idBascula = string.IsNullOrWhiteSpace(dto.idBascula) ? null : dto.idBascula.Trim(),
                estado = EstadoPesada,
                // Se liga desde el pesaje para que al finalizar no se mezclen tarimas de otra OF del mismo lote
                idTransferencia = idTransferencia,
                cancelado = false
            };

            _context.pesajeTarima.Add(tarima);

            try
            {
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // Respaldo de los índices únicos (idLote, correlativo) y codigoVineta
                return Conflict(new { mensaje = "Otra báscula registró una tarima al mismo tiempo, intente de nuevo" });
            }

            return Ok(new PesajeTarimaRegistradaDto
            {
                idPesaje = tarima.idPesaje,
                correlativo = tarima.correlativo,
                codigoVineta = tarima.codigoVineta,
                mensaje = "Tarima registrada"
            });
        }

        // POST api/pesaje/lotes/5/finalizar
        [HttpPost("lotes/{idLote}/finalizar")]
        public async Task<ActionResult<PesajeFinalizadoDto>> FinalizarLote(int idLote, FinalizarPesajeLoteDto dto)
        {
            var usuario = await ObtenerUsuarioActivoAsync(dto.user);
            if (usuario == null)
            {
                return BadRequest(new { mensaje = "user no existe o está inactivo" });
            }
            if (dto.idTransferencia is not int idTransferencia)
            {
                return BadRequest(new { mensaje = "idTransferencia es requerido" });
            }

            if (dto.idMotivoFinalizacion is int idMotivo
                && !await _context.motivoConciliacion.AnyAsync(m => m.idMotivo == idMotivo))
            {
                return BadRequest(new { mensaje = $"El motivo de finalización {idMotivo} no existe" });
            }
            if (dto.comentarioFinalizacion?.Trim().Length > 500)
            {
                return BadRequest(new { mensaje = "comentarioFinalizacion no puede exceder 500 caracteres" });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            // Mismo bloqueo que al registrar tarimas: no se puede pesar mientras se finaliza el lote
            var loteExiste = await _context.lotePliego
                .FromSqlInterpolated($"SELECT * FROM lotePliego WITH (UPDLOCK, HOLDLOCK) WHERE idLote = {idLote}")
                .AsNoTracking()
                .AnyAsync();

            if (!loteExiste)
            {
                return NotFound(new { mensaje = $"No se encontró el lote con el id {idLote}" });
            }

            // El lote ya se transfirió desde el frontend; el pesaje solo cierra esa transferencia, no crea otra ni toca el lote
            var transferencia = await ObtenerTransferenciaDelLoteAsync(idLote, idTransferencia);

            if (transferencia == null)
            {
                return NotFound(new { mensaje = $"La transferencia {idTransferencia} no existe o no es una transferencia de material del lote {idLote}" });
            }
            if (!EsTransferenciaPesable(transferencia))
            {
                return Conflict(new { mensaje = $"La transferencia {idTransferencia} está en estado '{transferencia.estado}', solo se puede finalizar en Pendiente o Parcial" });
            }

            // Solo las tarimas pesadas para esta transferencia
            var tarimas = await _context.pesajeTarima
                .Where(p => p.idTransferencia == idTransferencia && !p.cancelado && p.estado == EstadoPesada)
                .ToListAsync();

            if (tarimas.Count == 0)
            {
                return Conflict(new { mensaje = $"La transferencia {idTransferencia} no tiene tarimas pesadas" });
            }

            transferencia.estado = EstadoTransferenciaEntregado;
            transferencia.idMotivoFinalizacion = dto.idMotivoFinalizacion;
            transferencia.comentarioFinalizacion = string.IsNullOrWhiteSpace(dto.comentarioFinalizacion)
                ? null
                : dto.comentarioFinalizacion.Trim();

            foreach (var tarima in tarimas)
            {
                tarima.estado = EstadoEntregada;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new PesajeFinalizadoDto
            {
                idTransferencia = transferencia.idTransferencia,
                mensaje = "Pesaje finalizado"
            });
        }

        // PUT api/pesaje/transferencias/5/tarimas
        [HttpPut("transferencias/{idTransferencia}/tarimas")]
        public async Task<ActionResult<PesajeTarimasActualizadasDto>> PutTarimas(int idTransferencia, UpdatePesajeTarimasDto dto)
        {
            if (dto.idPesaje == null)
            {
                return BadRequest(new { mensaje = "idPesaje es obligatorio" });
            }
            if (dto.estado == null && dto.reimpresiones == null)
            {
                return BadRequest(new { mensaje = "Debe enviar estado o reimpresiones" });
            }

            string? estado = null;
            if (dto.estado != null)
            {
                estado = EstadosTarima.FirstOrDefault(e => string.Equals(e, dto.estado.Trim(), StringComparison.OrdinalIgnoreCase));
                if (estado == null)
                {
                    return BadRequest(new { mensaje = $"estado debe ser {string.Join(", ", EstadosTarima)}" });
                }
            }
            if (dto.reimpresiones < 0)
            {
                return BadRequest(new { mensaje = "reimpresiones no puede ser negativo" });
            }

            if (!await _context.transferenciaProceso.AnyAsync(t => t.idTransferencia == idTransferencia))
            {
                return NotFound(new { mensaje = $"No se encontró la transferencia con el id {idTransferencia}" });
            }

            int idPesaje = dto.idPesaje.Value;
            var reimpresiones = dto.reimpresiones;
            var filas = await _context.pesajeTarima
                .Where(p => p.idPesaje == idPesaje && p.idTransferencia == idTransferencia && !p.cancelado)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.estado, p => estado ?? p.estado)
                    .SetProperty(p => p.reimpresiones, p => reimpresiones ?? p.reimpresiones));

            if (filas == 0)
            {
                var tarima = await _context.pesajeTarima.AsNoTracking()
                    .Where(p => p.idPesaje == idPesaje)
                    .Select(p => new { p.idTransferencia, p.cancelado })
                    .FirstOrDefaultAsync();

                if (tarima == null || tarima.idTransferencia != idTransferencia)
                {
                    return NotFound(new { mensaje = $"La tarima {idPesaje} no pertenece a la transferencia {idTransferencia}" });
                }

                return Conflict(new { mensaje = "La tarima está cancelada" });
            }

            return Ok(new PesajeTarimasActualizadasDto
            {
                idTransferencia = idTransferencia,
                idPesaje = idPesaje,
                tarimasActualizadas = filas,
                mensaje = "Tarimas actualizadas"
            });
        }

        // DELETE api/pesaje/tarimas/5
        [HttpDelete("tarimas/{idPesaje}")]
        public async Task<IActionResult> CancelarTarima(int idPesaje)
        {
            // Update condicional: si la transferencia se finaliza entre la validación y el guardado, no se cancela.
            // La tarima ya viene ligada a su transferencia desde el pesaje; lo que la cierra es pasar a Entregada.
            var filas = await _context.pesajeTarima
                .Where(p => p.idPesaje == idPesaje && !p.cancelado && p.estado == EstadoPesada)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.cancelado, true));

            if (filas > 0)
            {
                return NoContent();
            }

            var tarima = await _context.pesajeTarima.AsNoTracking().FirstOrDefaultAsync(p => p.idPesaje == idPesaje);
            if (tarima == null)
            {
                return NotFound(new { mensaje = $"No se encontró la tarima con el id {idPesaje}" });
            }
            if (tarima.cancelado)
            {
                return Conflict(new { mensaje = "La tarima ya está cancelada" });
            }

            return Conflict(new { mensaje = "La tarima ya fue transferida o el lote se finalizó, no se puede cancelar" });
        }

        // La transferencia indicada, solo si es de material y pertenece al lote
        private Task<transferenciaProceso?> ObtenerTransferenciaDelLoteAsync(int idLote, int idTransferencia)
        {
            return _context.transferenciaProceso
                .FirstOrDefaultAsync(t => t.idTransferencia == idTransferencia
                    && t.idLote == idLote
                    && t.tipo == TipoTransferenciaMaterial);
        }

        private static bool EsTransferenciaPesable(transferenciaProceso transferencia)
        {
            return EstadosTransferenciaPesable.Any(e => string.Equals(e, transferencia.estado?.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        // Devuelve el user tal como está en la base si existe y está activo; si no, null
        private async Task<string?> ObtenerUsuarioActivoAsync(string? user)
        {
            var valor = user?.Trim();
            if (string.IsNullOrEmpty(valor))
            {
                return null;
            }

            return await _context.usuario
                .AsNoTracking()
                .Where(u => u.user == valor && u.status == true)
                .Select(u => u.user)
                .FirstOrDefaultAsync();
        }
    }
}
