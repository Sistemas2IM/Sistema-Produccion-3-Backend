namespace Sistema_Produccion_3_Backend.DTO.Flags.FlagDocumento
{
    public class UpdateFlagDocumentoDto
    {
        // Ignorados por el servidor: al desactivar se fijan activa = false, fechaRemocion = ahora y eventoRemocion = MANUAL
        public bool? activa { get; set; }

        public DateTime? fechaRemocion { get; set; }

        public string? eventoRemocion { get; set; }

        public string? removidoPor { get; set; }

        // Obligatorio solo en flags con efecto BLOQUEA
        public string? motivoRemocion { get; set; }
    }
}
