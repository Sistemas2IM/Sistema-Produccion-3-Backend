namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    public class TintaBaseDto
    {
        public int idTintaBase { get; set; }

        public string itemCodeSap { get; set; } = null!;

        public string descripcion { get; set; } = null!;

        public string? marca { get; set; }

        public string unidadSap { get; set; } = null!;

        public decimal factorGramos { get; set; }

        public bool activo { get; set; }

        public decimal existenciaGramos { get; set; }

        public DateTime? ultimoMovimiento { get; set; }
    }
}
