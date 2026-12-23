using Sistema_Produccion_3_Backend.DTO.SolicitudDeMateriales.LotePliego;

namespace Sistema_Produccion_3_Backend.DTO.Pesaje
{
    // Conserva la estructura de lotePliegoDto y agrega los datos que necesita la tablet de pesaje
    public class PesajeLoteDto : lotePliegoDto
    {
        // OF y clientes separados por coma cuando la solicitud tiene varias OF; el detalle va en ofs
        public string? of { get; set; }

        public string? cliente { get; set; }

        public List<PesajeLoteOfDto> ofs { get; set; } = new();

        public string? materialDescripcion { get; set; }

        public decimal? gramaje { get; set; }

        public string? maquinaDestino { get; set; }

        public List<PesajeTarimaDto> tarimas { get; set; } = new();
    }

    public class PesajeLoteOfDto
    {
        public int of { get; set; }

        public string? cliente { get; set; }
    }
}
