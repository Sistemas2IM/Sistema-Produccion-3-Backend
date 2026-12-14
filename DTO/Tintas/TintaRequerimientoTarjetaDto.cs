namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Datos de la OF, el proceso y el estado que comparten la tarjeta (T12) y el detalle (T13)
    public class TintaRequerimientoBaseDto
    {
        public int idRequerimiento { get; set; }

        public int oF { get; set; }

        public int idProceso { get; set; }

        public string? nombreProceso { get; set; }

        public string? clienteOf { get; set; }

        public string? productoOf { get; set; }

        public string? tipoDeOrden { get; set; }

        public bool reproceso { get; set; }

        // Pendiente de definir de dónde sale
        public int? prioridad { get; set; }

        public TintaRequerimientoColorDto color { get; set; } = null!;

        public int? idMaquina { get; set; }

        public string? nombreMaquina { get; set; }

        public string? idMaterialPlanificado { get; set; }

        public string? nombreMaterialPlanificado { get; set; }

        public decimal? pliegos { get; set; }

        public DateTime? fechaProgramada { get; set; }

        public int idEstado { get; set; }

        public string? nombreEstado { get; set; }

        public int? idEstadoPrevio { get; set; }

        public string? nombreEstadoPrevio { get; set; }

        public string? formulador { get; set; }

        public string? nombreFormulador { get; set; }

        public decimal? cantidadEstimada { get; set; }

        public decimal? coberturaPorcentaje { get; set; }

        public DateTime? fechaActualizacion { get; set; }
    }

    // Tarjeta del tablero de Carga de Trabajo (sin colecciones hijas)
    public class TintaRequerimientoTarjetaDto : TintaRequerimientoBaseDto
    {
        public TintaRequerimientoRecetaDto? receta { get; set; }

        public TintaRequerimientoIntentoDto? ultimoIntento { get; set; }

        public int? idSobranteReservado { get; set; }

        public string? codigoSobranteReservado { get; set; }

        public TintaRequerimientoLoteDto? loteActual { get; set; }

        public int entregasSinRecibir { get; set; }

        public TintaRequerimientoSolicitudDto? solicitudAbierta { get; set; }
    }

    public class TintaRequerimientoColorDto
    {
        public int idColor { get; set; }

        public string codigo { get; set; } = null!;

        public string? hexadecimal { get; set; }
    }

    public class TintaRequerimientoRecetaDto
    {
        public int idRecetaVersion { get; set; }

        public string? codigo { get; set; }

        public int numero { get; set; }
    }

    public class TintaRequerimientoIntentoDto
    {
        public int numero { get; set; }

        public int idEstado { get; set; }

        public string? nombreEstado { get; set; }

        public decimal? deltaE { get; set; }
    }

    public class TintaRequerimientoLoteDto
    {
        public int idLote { get; set; }

        public string? codigo { get; set; }

        public decimal existenciaGramos { get; set; }
    }

    public class TintaRequerimientoSolicitudDto
    {
        public int idSolicitud { get; set; }

        public string? codigo { get; set; }
    }
}
