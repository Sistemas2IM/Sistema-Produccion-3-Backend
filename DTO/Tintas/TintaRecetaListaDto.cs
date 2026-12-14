namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Fila de RecetasTintas: una receta (una por color) con su versión vigente (T18)
    public class TintaRecetaListaDto
    {
        public int idReceta { get; set; }

        public string codigo { get; set; } = null!;

        public bool activa { get; set; }

        public TintaRequerimientoColorDto color { get; set; } = null!;

        public TintaRecetaVersionVigenteDto? versionVigente { get; set; }

        public int totalVersiones { get; set; }

        // Nombres de los materiales de todas las versiones, sin repetir
        public List<string> materiales { get; set; } = new();

        public DateTime fechaCreacion { get; set; }

        // OFs distintas de los requerimientos que usaron alguna versión de la receta
        public int totalOfs { get; set; }

        public int? ultimaOf { get; set; }
    }

    public class TintaRecetaVersionVigenteDto
    {
        public int idRecetaVersion { get; set; }

        public int numero { get; set; }

        public string? idMaterial { get; set; }

        public string? nombreMaterial { get; set; }

        public DateTime fechaRegistro { get; set; }

        public List<TintaRecetaComponenteListaDto> componentes { get; set; } = new();
    }

    public class TintaRecetaComponenteListaDto
    {
        public int idTintaBase { get; set; }

        public string? descripcion { get; set; }

        public decimal gramosBase { get; set; }
    }
}
