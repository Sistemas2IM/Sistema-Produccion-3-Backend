namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Transición de un requerimiento: estado, datos editables y eventos de bitácora en una transacción (T16)
    public class UpdateTintaRequerimientoDto
    {
        // Estado que el frontend cree que tiene el requerimiento; si es otro se responde 409
        public int? idEstadoEsperado { get; set; }

        public int? idEstadoNuevo { get; set; }

        // Solo se usa si viene idEstadoNuevo; null lo limpia
        public int? idEstadoPrevio { get; set; }

        // Si viene, reemplaza los cinco campos editables (null vacía el campo)
        public TintaRequerimientoDatosDto? datos { get; set; }

        // Bajas lógicas del documento; no reemplazan el estado 47 Cancelada
        public bool? cancelado { get; set; }

        public bool? archivado { get; set; }

        public List<TintaRequerimientoEventoDto>? eventos { get; set; }

        public string? usuario { get; set; }
    }

    public class TintaRequerimientoDatosDto
    {
        public int? idReferencia { get; set; }

        public decimal? coberturaPorcentaje { get; set; }

        public decimal? cantidadEstimada { get; set; }

        public int? idRecetaVersion { get; set; }

        public string? formulador { get; set; }
    }

    public class TintaRequerimientoEventoDto
    {
        public int? idTipoEvento { get; set; }

        public string? comentario { get; set; }

        public int? estadoAnterior { get; set; }

        public int? estadoNuevo { get; set; }

        public int? idIntento { get; set; }

        public int? idLote { get; set; }

        // true para ligar el evento al lote que se crea en la misma llamada (T25)
        public bool? alLoteNuevo { get; set; }
    }
}
