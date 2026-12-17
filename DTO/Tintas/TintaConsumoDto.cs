namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Consumo real de un requerimiento cerrado, para comparar con lo estimado (T44)
    public class TintaConsumoDto
    {
        public int idRequerimiento { get; set; }

        public int oF { get; set; }

        public string? clienteOf { get; set; }

        public string? productoOf { get; set; }

        public TintaRequerimientoColorDto color { get; set; } = null!;

        public DateTime? fechaCierre { get; set; }

        public decimal? pliegos { get; set; }

        public int? pliegosEntregados { get; set; }

        public decimal? coberturaPorcentaje { get; set; }

        public decimal? cantidadEstimada { get; set; }

        // Suma de las asignaciones de consumo
        public decimal consumoGramos { get; set; }

        public List<TintaConsumoAsignacionDto> asignaciones { get; set; } = new();
    }

    public class TintaConsumoAsignacionDto
    {
        public int idLote { get; set; }

        public string? codigoLote { get; set; }

        public decimal cantidad { get; set; }

        public string? metodo { get; set; }
    }
}
