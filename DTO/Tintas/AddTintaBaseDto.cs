namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    public class AddTintaBaseDto
    {
        // Artículo de SAP elegido en el buscador (T07)
        public string? itemCodeSap { get; set; }

        public string? descripcion { get; set; }

        public string? marca { get; set; }

        public string? unidadSap { get; set; }

        // Gramos que tiene una unidad de SAP (Kilogramos 1000, Lata 2.5 kg 2500)
        public decimal factorGramos { get; set; }

        // Usuario que registra la tinta base
        public string? usuario { get; set; }
    }
}
