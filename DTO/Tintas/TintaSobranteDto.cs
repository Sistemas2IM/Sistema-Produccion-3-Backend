namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Sobrante con su origen, reserva y existencia en laboratorio (T30)
    public class TintaSobranteDto
    {
        public int idSobrante { get; set; }

        public string codigo { get; set; } = null!;

        public TintaRequerimientoColorDto color { get; set; } = null!;

        public int? idRecetaVersion { get; set; }

        public string? codigoReceta { get; set; }

        public int? numeroVersion { get; set; }

        public string? idMaterial { get; set; }

        public string? nombreMaterial { get; set; }

        public int? idLoteOrigen { get; set; }

        public string? codigoLoteOrigen { get; set; }

        public int? idRequerimientoOrigen { get; set; }

        public int? oFOrigen { get; set; }

        public int? idRequerimientoReserva { get; set; }

        public int? oFReserva { get; set; }

        public string? ubicacion { get; set; }

        public decimal? cieL { get; set; }

        public decimal? cieA { get; set; }

        public decimal? cieB { get; set; }

        public DateTime fechaOrigen { get; set; }

        public DateOnly? fechaVencimiento { get; set; }

        public decimal existenciaGramos { get; set; }

        public DateTime? ultimoMovimiento { get; set; }
    }
}
