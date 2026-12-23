using System.Globalization;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    /// <summary>
    /// Pendiente de liquidación → (recepción) → En revisión → (revisión) → (autorización) → Cerrada.
    /// Quién hace cada paso lo deciden solo los permisos. Datos, estado y bitácora van en una transacción.
    /// </summary>
    public interface ILiquidacionGiraService
    {
        /// <summary>null si la gira no existe.</summary>
        Task<DetalleLiquidacionDto?> ObtenerAsync(int idGira, string usuario, CancellationToken ct);
        /// <summary>Se puede corregir hasta que se marque como revisada.</summary>
        Task<string> RecibirAsync(int idGira, RecepcionValoresDto dto, string usuario, CancellationToken ct);
        Task<string> RevisarAsync(int idGira, string usuario, CancellationToken ct);
        Task<string> AutorizarAsync(int idGira, string usuario, CancellationToken ct);
    }

    public class LiquidacionGiraService : ILiquidacionGiraService
    {
        private readonly base_nuevaContext _context;
        private readonly IGiraRutaService _giras;

        public LiquidacionGiraService(base_nuevaContext context, IGiraRutaService giras)
        {
            _context = context;
            _giras = giras;
        }

        public async Task<DetalleLiquidacionDto?> ObtenerAsync(int idGira, string usuario, CancellationToken ct)
        {
            var gira = await _giras.ObtenerAsync(idGira, usuario, ct);
            return gira is null ? null : new DetalleLiquidacionDto
            {
                gira = gira,
                paradas = gira.paradas,
                gastos = gira.gastos,
                esperado = ReglasLiquidacion.Calcular(gira),
                recibido = gira.liquidacion,
                bitacora = gira.bitacora
            };
        }

        public async Task<string> RecibirAsync(int idGira, RecepcionValoresDto dto, string usuario, CancellationToken ct)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            var gira = await _context.BloquearGiraAsync(idGira, ct);
            var liquidacion = await _context.liquidacionGira.FindAsync(new object[] { idGira }, ct);

            if (gira.idEstado != EstadoGira.PendienteLiquidacion && gira.idEstado != EstadoGira.EnRevision)
                throw new LogisticaConflictoException("Solo se reciben valores de una gira pendiente de liquidación.");
            if (liquidacion?.revisadoPor is not null)
                throw new LogisticaConflictoException("La liquidación ya fue revisada; la recepción no se puede corregir.");

            var esperado = ReglasLiquidacion.Calcular((await _giras.CargarDetalleAsync<GiraRutaDto>(idGira, ct))!);
            var comentario = string.IsNullOrWhiteSpace(dto.comentario) ? null : dto.comentario.Trim();
            if (comentario is null && !ReglasLiquidacion.Cuadra(esperado, dto))
                throw new LogisticaReglaException("Lo recibido no coincide con lo esperado. Explica la diferencia en el comentario.");

            var correccion = liquidacion?.valoresRecibidos == true;
            if (correccion && liquidacion!.efectivoRecibido == dto.efectivoRecibido && liquidacion.chequesRecibidos == dto.chequesRecibidos
                && liquidacion.quedanRecibidos == dto.quedanRecibidos && liquidacion.comentario == comentario)
                return "Valores recibidos."; // mismo envío repetido: no hay nada que corregir

            var ahora = DateTime.Now;
            if (liquidacion is null)
            {
                liquidacion = new liquidacionGira { idGira = idGira, registradoPor = usuario, fechaRegistro = ahora };
                _context.liquidacionGira.Add(liquidacion);
            }
            else Actualizada(liquidacion, usuario, ahora);

            liquidacion.efectivoRecibido = dto.efectivoRecibido;
            liquidacion.chequesRecibidos = dto.chequesRecibidos;
            liquidacion.quedanRecibidos = dto.quedanRecibidos;
            liquidacion.comentario = comentario;
            liquidacion.valoresRecibidos = true;
            liquidacion.recibidoPor = usuario;
            liquidacion.fechaRecepcion = ahora;

            var anterior = gira.idEstado;
            CambiarEstado(gira, EstadoGira.EnRevision, usuario, ahora);
            Registrar(gira, EventoBitacoraLogistica.ValoresRecibidos, usuario, ahora,
                $"{(correccion ? "Corrección: " : "")}${dto.efectivoRecibido!.Value.ToString("N2", CultureInfo.InvariantCulture)} en efectivo, "
                + $"{dto.chequesRecibidos} cheques y {dto.quedanRecibidos} quedan" + (comentario is null ? "" : $". {comentario}"),
                anterior);

            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return correccion ? "Recepción corregida." : "Valores recibidos.";
        }

        public async Task<string> RevisarAsync(int idGira, string usuario, CancellationToken ct)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            var (gira, liquidacion) = await EnRevisionAsync(idGira, ct);
            if (liquidacion.revisadoPor is not null) throw new LogisticaConflictoException("La liquidación ya fue revisada.");

            var ahora = DateTime.Now;
            liquidacion.revisadoPor = usuario;
            liquidacion.fechaRevision = ahora;
            Actualizada(liquidacion, usuario, ahora);
            Registrar(gira, EventoBitacoraLogistica.LiquidacionRevisada, usuario, ahora, "Liquidación revisada", gira.idEstado);

            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return "Liquidación revisada.";
        }

        public async Task<string> AutorizarAsync(int idGira, string usuario, CancellationToken ct)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            var (gira, liquidacion) = await EnRevisionAsync(idGira, ct);
            if (liquidacion.revisadoPor is null) throw new LogisticaConflictoException("Falta revisar la liquidación antes de autorizar.");

            var ahora = DateTime.Now;
            liquidacion.autorizadoPor = usuario;
            liquidacion.fechaAutorizacion = ahora;
            Actualizada(liquidacion, usuario, ahora);
            CambiarEstado(gira, EstadoGira.Cerrada, usuario, ahora);
            Registrar(gira, EventoBitacoraLogistica.LiquidacionAutorizada, usuario, ahora, "En revisión → Cerrada", EstadoGira.EnRevision);

            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return "Liquidación autorizada. La gira quedó cerrada.";
        }

        private async Task<(giraRuta gira, liquidacionGira liquidacion)> EnRevisionAsync(int idGira, CancellationToken ct)
        {
            var gira = await _context.BloquearGiraAsync(idGira, ct);
            if (gira.idEstado == EstadoGira.PendienteLiquidacion)
                throw new LogisticaConflictoException("Primero registra la recepción de valores.");
            var liquidacion = gira.idEstado == EstadoGira.EnRevision
                ? await _context.liquidacionGira.FindAsync(new object[] { idGira }, ct)
                : null;
            return liquidacion is { valoresRecibidos: true }
                ? (gira, liquidacion)
                : throw new LogisticaConflictoException("La liquidación debe estar En revisión.");
        }

        private static void CambiarEstado(giraRuta gira, int estado, string usuario, DateTime ahora)
        {
            gira.idEstado = estado;
            gira.actualizadoPor = usuario;
            gira.fechaActualizacion = ahora;
        }

        private static void Actualizada(liquidacionGira l, string usuario, DateTime ahora) =>
            (l.actualizadoPor, l.fechaActualizacion) = (usuario, ahora);

        /// <summary>Los estados solo se anotan si el evento cambió el de la gira.</summary>
        private void Registrar(giraRuta gira, int idTipoEvento, string usuario, DateTime ahora, string comentario, int estadoAnterior)
        {
            var cambio = estadoAnterior != gira.idEstado;
            _context.bitacoraGira.Add(new bitacoraGira
            {
                idGira = gira.idGira,
                idTipoEvento = idTipoEvento,
                comentario = comentario,
                estadoAnterior = cambio ? estadoAnterior : null,
                estadoNuevo = cambio ? gira.idEstado : null,
                usuario = usuario,
                fecha = ahora
            });
        }
    }
}
