namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Lote formulado con su existencia y balance (T41)
    public class TintaLoteListaDto
    {
        public int idLote { get; set; }

        public string codigo { get; set; } = null!;

        public TintaRequerimientoColorDto color { get; set; } = null!;

        public int idRequerimientoOrigen { get; set; }

        public int oFOrigen { get; set; }

        public int idRecetaVersion { get; set; }

        public string? codigoReceta { get; set; }

        public int numeroVersion { get; set; }

        public string? idMaterial { get; set; }

        public string? nombreMaterial { get; set; }

        public decimal cantidadPreparada { get; set; }

        public string? ubicacion { get; set; }

        public DateTime fechaPreparacion { get; set; }

        public decimal existenciaGramos { get; set; }

        // Entregas a máquina todavía sin confirmar; el frontend calcula lo disponible
        public decimal entregadoSinRecibirGramos { get; set; }

        public TintaDetalleBalanceDto? balance { get; set; }
    }

    // Movimiento del kardex (T42)
    public class TintaMovimientoKardexDto
    {
        public int idMovimiento { get; set; }

        public string tipoMovimiento { get; set; } = null!;

        // Base, Lote o Sobrante
        public string? tipoExistencia { get; set; }

        public int? idExistencia { get; set; }

        public string? codigoExistencia { get; set; }

        public string? descripcion { get; set; }

        public decimal cantidad { get; set; }

        // Solo cuando se pide un ítem: saldo acumulado del ítem hasta este movimiento
        public decimal? saldoGramos { get; set; }

        public int? idRequerimiento { get; set; }

        public int? oF { get; set; }

        // Documento vinculado: código de la solicitud, del lote o "Entrega N"
        public string? referencia { get; set; }

        public string? transferenciaSap { get; set; }

        public int? idMotivoDesecho { get; set; }

        public string? nombreMotivoDesecho { get; set; }

        public string? motivo { get; set; }

        public DateTime fechaMovimiento { get; set; }

        public string? registradoPor { get; set; }

        public string? nombreRegistradoPor { get; set; }
    }

    public class TintaKardexDto
    {
        public int total { get; set; }

        public List<TintaMovimientoKardexDto> items { get; set; } = new();
    }
}
