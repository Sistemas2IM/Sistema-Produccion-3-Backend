namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    public class AddTintaColorDto
    {
        public string? codigo { get; set; }

        public string? nombre { get; set; }

        // Nullable para poder exigirlo: un bool sin enviar llegaría como false
        public bool? esPantone { get; set; }

        public string? hexadecimal { get; set; }

        public decimal? cmykC { get; set; }

        public decimal? cmykM { get; set; }

        public decimal? cmykY { get; set; }

        public decimal? cmykK { get; set; }

        public byte? rgbR { get; set; }

        public byte? rgbG { get; set; }

        public byte? rgbB { get; set; }

        // Usuario que registra el color
        public string? usuario { get; set; }
    }
}
