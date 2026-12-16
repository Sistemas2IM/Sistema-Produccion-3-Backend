namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Aprobación o rechazo de un intento enviado; al aprobar crea la receta o versión indicada (T23)
    public class EvaluarTintaIntentoDto
    {
        // Estado que el frontend cree que tiene el intento (49 Enviado)
        public int? idEstadoEsperado { get; set; }

        // 50 Aprobado o 51 Rechazado
        public int? idEstado { get; set; }

        public int? idEstadoRequerimientoEsperado { get; set; }

        public int? idEstadoRequerimientoNuevo { get; set; }

        // "Conforme" o "No conforme"
        public string? resultadoVisual { get; set; }

        // Obligatorio al rechazar
        public int? idMotivoRechazo { get; set; }

        public string? comentarioEvaluacion { get; set; }

        // Si viene, reemplaza la justificación del intento (ej. ΔE fuera de tolerancia aceptado)
        public string? justificacion { get; set; }

        // Obligatorio al aprobar; null al rechazar
        public TintaPlanRecetaDto? planReceta { get; set; }

        public List<TintaRequerimientoEventoDto>? eventos { get; set; }

        public string? usuario { get; set; }
    }

    public class TintaPlanRecetaDto
    {
        // "nueva", "version" o "verificada"
        public string? accion { get; set; }

        public string? nota { get; set; }
    }
}
