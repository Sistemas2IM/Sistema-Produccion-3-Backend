namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Existencia en bodega SAP (OITW.OnHand) de un artículo, en la unidad de inventario de SAP
    public class SapExistenciaTintaDto
    {
        public string itemCode { get; set; } = null!;

        public string? unidadSap { get; set; }

        public decimal existenciaTotal { get; set; }

        public List<SapExistenciaAlmacenDto> porAlmacen { get; set; } = new();
    }

    public class SapExistenciaAlmacenDto
    {
        public string almacen { get; set; } = null!;

        public decimal existencia { get; set; }
    }
}
