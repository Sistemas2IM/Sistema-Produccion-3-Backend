namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Evento de la bitácora de un requerimiento de tinta (T17)
    public class BitacoraRequerimientoTintaDto
    {
        public int idEvento { get; set; }

        public int idTipoEvento { get; set; }

        public string? nombreTipoEvento { get; set; }

        public string? comentario { get; set; }

        public int? estadoAnterior { get; set; }

        public string? nombreEstadoAnterior { get; set; }

        public int? estadoNuevo { get; set; }

        public string? nombreEstadoNuevo { get; set; }

        public int? idIntento { get; set; }

        public int? numeroIntento { get; set; }

        public int? idLote { get; set; }

        public string? codigoLote { get; set; }

        public string? usuario { get; set; }

        public string? nombreUsuario { get; set; }

        public DateTime fecha { get; set; }
    }
}
