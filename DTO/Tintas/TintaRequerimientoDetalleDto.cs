namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Detalle completo de un requerimiento para DetalleRequerimientoModal (T13).
    // También es la respuesta de las acciones T16, T21-T23, T25-T29 y T31
    public class TintaRequerimientoDetalleDto : TintaRequerimientoBaseDto
    {
        // Texto de procesoImpresora.tintas (ej. "2 PANTONES")
        public string? tintasProceso { get; set; }

        public int? idReferencia { get; set; }

        public string? nombreReferencia { get; set; }

        public DateTime? fechaCierre { get; set; }

        public bool cancelado { get; set; }

        public bool archivado { get; set; }

        public string registradoPor { get; set; } = null!;

        public string? nombreRegistradoPor { get; set; }

        public DateTime fechaRegistro { get; set; }

        public string? actualizadoPor { get; set; }

        public string? nombreActualizadoPor { get; set; }

        public TintaDetalleRecetaVersionDto? recetaVersion { get; set; }

        public List<TintaDetalleIntentoDto> intentos { get; set; } = new();

        public List<TintaDetalleLoteDto> lotes { get; set; } = new();

        public List<TintaDetalleEntregaDto> entregas { get; set; } = new();

        public List<TintaDetalleDevolucionDto> devoluciones { get; set; } = new();

        public TintaDetalleSobranteDto? sobranteReservado { get; set; }

        public List<TintaDetalleSolicitudDto> solicitudes { get; set; } = new();

        public List<TintaDetalleAsignacionDto> asignaciones { get; set; } = new();
    }

    public class TintaDetalleRecetaVersionDto
    {
        public int idRecetaVersion { get; set; }

        public int idReceta { get; set; }

        public string? codigoReceta { get; set; }

        public int numero { get; set; }

        public string? idMaterial { get; set; }

        public string? nombreMaterial { get; set; }

        public List<TintaDetalleRecetaComponenteDto> componentes { get; set; } = new();
    }

    public class TintaDetalleRecetaComponenteDto
    {
        public int idTintaBase { get; set; }

        public string? itemCodeSap { get; set; }

        public string? descripcion { get; set; }

        public decimal gramosBase { get; set; }
    }

    public class TintaDetalleIntentoDto
    {
        public int idIntento { get; set; }

        public int numero { get; set; }

        public string? tipoIntento { get; set; }

        public int? idRecetaVersionBase { get; set; }

        public string? codigoRecetaBase { get; set; }

        public int? numeroVersionBase { get; set; }

        public string? idMaterial { get; set; }

        public string? nombreMaterial { get; set; }

        public int? idReferencia { get; set; }

        public string? nombreReferencia { get; set; }

        public string? formulador { get; set; }

        public string? nombreFormulador { get; set; }

        public decimal? cieL { get; set; }

        public decimal? cieA { get; set; }

        public decimal? cieB { get; set; }

        public decimal? deltaE { get; set; }

        public decimal? densidad { get; set; }

        public decimal? blancura { get; set; }

        public string? justificacion { get; set; }

        public string? observaciones { get; set; }

        public string? evaluadoPor { get; set; }

        public string? nombreEvaluadoPor { get; set; }

        public DateTime? fechaEvaluacion { get; set; }

        public string? resultadoVisual { get; set; }

        public int? idMotivoRechazo { get; set; }

        public string? nombreMotivoRechazo { get; set; }

        public string? comentarioEvaluacion { get; set; }

        public int idEstado { get; set; }

        public string? nombreEstado { get; set; }

        public DateTime fechaRegistro { get; set; }

        public List<TintaDetalleIntentoComponenteDto> componentes { get; set; } = new();
    }

    public class TintaDetalleIntentoComponenteDto
    {
        public int idIntentoComponente { get; set; }

        public int idTintaBase { get; set; }

        public string? itemCodeSap { get; set; }

        public string? descripcion { get; set; }

        public string? marca { get; set; }

        public decimal gramosBase { get; set; }
    }

    public class TintaDetalleLoteDto
    {
        public int idLote { get; set; }

        public string? codigo { get; set; }

        // true si el lote se creó para este requerimiento; false si es compartido
        public bool esPropio { get; set; }

        public int idRequerimientoOrigen { get; set; }

        public int? oFOrigen { get; set; }

        public int idRecetaVersion { get; set; }

        public string? codigoReceta { get; set; }

        public int? numeroVersion { get; set; }

        public decimal? cantidadSugerida { get; set; }

        public decimal cantidadPreparada { get; set; }

        public string? ubicacion { get; set; }

        public string? formulador { get; set; }

        public string? nombreFormulador { get; set; }

        public DateTime fechaPreparacion { get; set; }

        public decimal existenciaGramos { get; set; }

        public List<TintaDetalleLoteComponenteDto> componentes { get; set; } = new();

        public TintaDetalleBalanceDto? balance { get; set; }
    }

    public class TintaDetalleLoteComponenteDto
    {
        public int idLoteComponente { get; set; }

        public int? idTintaBase { get; set; }

        public int? idSobrante { get; set; }

        public string? codigoSobrante { get; set; }

        public string? descripcion { get; set; }

        public decimal? gramosCalculados { get; set; }

        public decimal gramosReales { get; set; }

        public bool esAjuste { get; set; }

        public int? idIntentoAjuste { get; set; }

        public int? numeroIntentoAjuste { get; set; }
    }

    // Viene de vw_balanceLoteTinta
    public class TintaDetalleBalanceDto
    {
        public decimal preparadoGramos { get; set; }

        public decimal entregadoGramos { get; set; }

        public decimal recibidoGramos { get; set; }

        public decimal devueltoGramos { get; set; }

        public decimal desechoProduccionGramos { get; set; }

        public decimal desechoLaboratorioGramos { get; set; }

        public decimal remanenteLaboratorioGramos { get; set; }

        public decimal consumoProduccionGramos { get; set; }
    }

    public class TintaDetalleEntregaDto
    {
        public int idEntrega { get; set; }

        public int numero { get; set; }

        public int idLote { get; set; }

        public string? codigoLote { get; set; }

        public decimal cantidad { get; set; }

        public int? idMaquina { get; set; }

        public string? nombreMaquina { get; set; }

        public string? entregadoPor { get; set; }

        public string? nombreEntregadoPor { get; set; }

        public DateTime fechaEntrega { get; set; }

        public bool recibido { get; set; }

        public decimal? cantidadRecibida { get; set; }

        public string? recibidoPor { get; set; }

        public string? nombreRecibidoPor { get; set; }

        public DateTime? fechaRecepcion { get; set; }
    }

    public class TintaDetalleDevolucionDto
    {
        public int idDevolucion { get; set; }

        public int idLote { get; set; }

        public string? codigoLote { get; set; }

        public decimal cantidad { get; set; }

        public bool utilizable { get; set; }

        public int? idSobrante { get; set; }

        public string? codigoSobrante { get; set; }

        public int? idMotivoDesecho { get; set; }

        public string? nombreMotivoDesecho { get; set; }

        public DateTime fechaDevolucion { get; set; }

        public string? registradoPor { get; set; }

        public string? nombreRegistradoPor { get; set; }
    }

    public class TintaDetalleSobranteDto
    {
        public int idSobrante { get; set; }

        public string? codigo { get; set; }

        public decimal existenciaGramos { get; set; }

        public string? ubicacion { get; set; }
    }

    public class TintaDetalleSolicitudDto
    {
        public int idSolicitud { get; set; }

        public string? codigo { get; set; }

        public int idEstado { get; set; }

        public string? nombreEstado { get; set; }
    }

    public class TintaDetalleAsignacionDto
    {
        public int idAsignacion { get; set; }

        public int idLote { get; set; }

        public string? codigoLote { get; set; }

        public decimal cantidad { get; set; }

        public string? metodo { get; set; }

        public string? registradoPor { get; set; }

        public string? nombreRegistradoPor { get; set; }

        public DateTime fechaRegistro { get; set; }
    }
}
