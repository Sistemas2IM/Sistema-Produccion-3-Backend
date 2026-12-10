namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    public class TintaColorDto
    {
        public int idColor { get; set; }

        public string codigo { get; set; } = null!;

        public string? nombre { get; set; }

        public bool esPantone { get; set; }

        public string? hexadecimal { get; set; }

        public decimal? cmykC { get; set; }

        public decimal? cmykM { get; set; }

        public decimal? cmykY { get; set; }

        public decimal? cmykK { get; set; }

        public byte? rgbR { get; set; }

        public byte? rgbG { get; set; }

        public byte? rgbB { get; set; }

        public bool activo { get; set; }
    }
}
