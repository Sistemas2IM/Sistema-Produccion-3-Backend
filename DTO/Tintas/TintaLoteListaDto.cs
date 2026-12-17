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

}
