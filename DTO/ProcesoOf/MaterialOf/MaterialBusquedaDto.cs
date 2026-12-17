namespace Sistema_Produccion_3_Backend.DTO.ProcesoOf.MaterialOf
{
    // Resultado del buscador de sustratos (T45 del módulo de Tintas)
    public class MaterialBusquedaDto
    {
        public string idMaterial { get; set; } = null!;

        public string? nombreMaterial { get; set; }

        public string? tipoMaterial { get; set; }

        public string? marca { get; set; }
    }
}
