namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Registro de un intento con sus componentes; si se envía a aprobación también mueve el requerimiento (T21)
    public class AddTintaIntentoDto
    {
        public int? idRequerimiento { get; set; }

        // Estado que el frontend cree que tiene el requerimiento; si es otro se responde 409
        public int? idEstadoRequerimientoEsperado { get; set; }

        // Solo cuando el intento se envía (idEstado 49)
        public int? idEstadoRequerimientoNuevo { get; set; }

        public TintaIntentoDatosDto? intento { get; set; }

        public List<TintaRequerimientoEventoDto>? eventos { get; set; }

        public string? usuario { get; set; }
    }

    public class TintaIntentoDatosDto
    {
        // "Formulación" o "Verificación"
        public string? tipoIntento { get; set; }

        // Obligatorio en las verificaciones
        public int? idRecetaVersionBase { get; set; }

        public string? idMaterial { get; set; }

        public int? idReferencia { get; set; }

        public string? formulador { get; set; }

        public decimal? cieL { get; set; }

        public decimal? cieA { get; set; }

        public decimal? cieB { get; set; }

        public decimal? deltaE { get; set; }

        public decimal? densidad { get; set; }

        public decimal? blancura { get; set; }

        public string? justificacion { get; set; }

        public string? observaciones { get; set; }

        // 48 Borrador o 49 Enviado
        public int? idEstado { get; set; }

        public List<TintaIntentoComponenteDatosDto>? componentes { get; set; }
    }

    public class TintaIntentoComponenteDatosDto
    {
        public int? idTintaBase { get; set; }

        // Gramos por base de 10 g
        public decimal? gramosBase { get; set; }
    }
}
