namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // itemCodeSap, descripcion y unidadSap vienen de SAP y no se editan
    public class UpdateTintaBaseDto
    {
        public string? marca { get; set; }

        public decimal factorGramos { get; set; }

        // Nullable para poder exigirlo: un bool sin enviar llegaría como false
        public bool? activo { get; set; }

        // Usuario que actualiza la tinta base
        public string? usuario { get; set; }
    }
}
