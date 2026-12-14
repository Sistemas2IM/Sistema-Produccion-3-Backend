namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Proceso de impresión planificado que puede necesitar tinta, con los requerimientos que ya tiene
    public class TintaCandidatoDto
    {
        public int idProceso { get; set; }

        public int oF { get; set; }

        public string? nombreProceso { get; set; }

        public string? clienteOf { get; set; }

        public string? productoOf { get; set; }

        public int? idMaquina { get; set; }

        public string? nombreMaquina { get; set; }

        public DateTime? fechaProgramada { get; set; }

        public string? idMaterial { get; set; }

        public string? nombreMaterial { get; set; }

        public decimal? pliegos { get; set; }

        // Texto de procesoImpresora.tintas (ej. "4/0 + 1 PANTONE")
        public string? tintasProceso { get; set; }

        public List<TintaCandidatoRequerimientoDto> requerimientos { get; set; } = new();
    }

    public class TintaCandidatoRequerimientoDto
    {
        public int idRequerimiento { get; set; }

        public int idColor { get; set; }

        public string? codigoColor { get; set; }

        public int idEstado { get; set; }

        public string? nombreEstado { get; set; }
    }
}
