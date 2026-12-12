namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Artículo de SAP (OITM) del grupo de tintas, para dar de alta una tinta base
    public class SapArticuloTintaDto
    {
        public string itemCode { get; set; } = null!;

        public string? itemName { get; set; }

        public string? unidadInventario { get; set; }
    }
}
