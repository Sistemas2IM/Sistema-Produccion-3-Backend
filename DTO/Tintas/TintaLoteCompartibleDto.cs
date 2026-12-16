namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Lote con existencia que podría servir a otro requerimiento del mismo color (T24)
    public class TintaLoteCompartibleDto
    {
        public int idLote { get; set; }

        public string codigo { get; set; } = null!;

        public int idRequerimientoOrigen { get; set; }

        public int oFOrigen { get; set; }

        public int idRecetaVersion { get; set; }

        public string? codigoReceta { get; set; }

        public int numeroVersion { get; set; }

        public string? idMaterial { get; set; }

        public string? nombreMaterial { get; set; }

        public DateTime fechaPreparacion { get; set; }

        public decimal cantidadPreparada { get; set; }

        public decimal existenciaGramos { get; set; }

        public string? ubicacion { get; set; }
    }
}
