namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Encabezado común de la lista (T34) y del detalle (T35) de solicitudes a bodega
    public class TintaSolicitudBaseDto<TLinea>
    {
        public int idSolicitud { get; set; }

        public string codigo { get; set; } = null!;

        public DateTime fechaSolicitud { get; set; }

        public string? solicitadoPor { get; set; }

        public string? nombreSolicitadoPor { get; set; }

        public string? motivo { get; set; }

        public int idEstado { get; set; }

        public string? nombreEstado { get; set; }

        public bool cancelado { get; set; }

        public List<TintaSolicitudRequerimientoDto> requerimientos { get; set; } = new();

        public List<TLinea> lineas { get; set; } = new();
    }

    // Solicitud a bodega con requerimientos y líneas resumidas (T34)
    public class TintaSolicitudListaDto : TintaSolicitudBaseDto<TintaSolicitudLineaDto>
    {
    }

    // Detalle para DetalleSolicitudModal; también es la respuesta de T37 a T40 (T35)
    public class TintaSolicitudDetalleDto : TintaSolicitudBaseDto<TintaSolicitudLineaDetalleDto>
    {
    }

    public class TintaSolicitudRequerimientoDto
    {
        public int idRequerimiento { get; set; }

        public int oF { get; set; }

        public string? codigoColor { get; set; }

        public string? hexadecimal { get; set; }

        public decimal? pliegos { get; set; }
    }

    public class TintaSolicitudLineaDto
    {
        public int idLinea { get; set; }

        public int idTintaBase { get; set; }

        public string? descripcion { get; set; }

        public string? unidadSap { get; set; }

        // En la unidad de SAP
        public decimal cantidadSolicitada { get; set; }

        // Suma de las entregas de bodega de la línea
        public decimal cantidadEntregada { get; set; }

        // Suma de las entregas de bodega ya recibidas en laboratorio
        public decimal cantidadRecibida { get; set; }

        public bool enCompras { get; set; }
    }

    public class TintaSolicitudLineaDetalleDto : TintaSolicitudLineaDto
    {
        public string? itemCodeSap { get; set; }

        public string? marca { get; set; }

        public decimal factorGramos { get; set; }

        public List<TintaSolicitudEntregaDto> entregas { get; set; } = new();
    }

    public class TintaSolicitudEntregaDto
    {
        public int idEntregaBodega { get; set; }

        public decimal cantidad { get; set; }

        public string? transferenciaSap { get; set; }

        public string? entregadoPor { get; set; }

        public string? nombreEntregadoPor { get; set; }

        public DateTime fechaEntrega { get; set; }

        public bool recibido { get; set; }

        public string? recibidoPor { get; set; }

        public string? nombreRecibidoPor { get; set; }

        public DateTime? fechaRecepcion { get; set; }
    }

    // Alta de una solicitud con sus líneas y los requerimientos que pasan a Pendiente material (T36)
    public class AddTintaSolicitudDto
    {
        public string? motivo { get; set; }

        // Estado inicial de la solicitud (tipoReporte 18)
        public int? idEstado { get; set; }

        public List<AddTintaSolicitudLineaDto>? lineas { get; set; }

        public List<TintaSolicitudTransicionDto>? requerimientos { get; set; }

        public string? usuario { get; set; }
    }

    public class AddTintaSolicitudLineaDto
    {
        public int? idTintaBase { get; set; }

        // En la unidad de SAP
        public decimal? cantidadSolicitada { get; set; }
    }

    // Cambio de estado, motivo o baja de la solicitud; puede regresar los requerimientos a su estado previo (T37)
    public class UpdateTintaSolicitudDto
    {
        public int? idEstadoEsperado { get; set; }

        public int? idEstadoNuevo { get; set; }

        // Reemplaza el motivo (null lo vacía)
        public string? motivo { get; set; }

        public bool? cancelado { get; set; }

        public bool? archivado { get; set; }

        public List<TintaSolicitudTransicionDto>? requerimientos { get; set; }

        public string? usuario { get; set; }
    }

    // Bodega registra una entrega de una línea; no mueve existencia (T38)
    public class AddTintaSolicitudEntregaDto
    {
        public int? idLinea { get; set; }

        // En la unidad de SAP
        public decimal? cantidad { get; set; }

        public string? transferenciaSap { get; set; }

        // true quita la marca "en compras" de la línea
        public bool? quitarEnCompras { get; set; }

        public TintaSolicitudEstadoDto? solicitud { get; set; }

        public string? usuario { get; set; }
    }

    // El laboratorio confirma lo recibido de bodega; aquí entra la existencia (T39)
    public class RecepcionTintaSolicitudEntregaDto
    {
        // Entradas en gramos (cantidad × factorGramos, calculado por el frontend)
        public List<TintaMovimientoDto>? movimientos { get; set; }

        public TintaSolicitudEstadoDto? solicitud { get; set; }

        // Requerimientos que se liberan si la solicitud queda completa
        public List<TintaSolicitudTransicionDto>? requerimientos { get; set; }

        public string? usuario { get; set; }
    }

    // Marca o desmarca la línea en compras (T40)
    public class EnComprasTintaSolicitudLineaDto
    {
        public bool? enCompras { get; set; }

        public TintaSolicitudEstadoDto? solicitud { get; set; }

        public string? usuario { get; set; }
    }

    public class TintaSolicitudEstadoDto
    {
        public int? idEstadoEsperado { get; set; }

        public int? idEstadoNuevo { get; set; }
    }

    // Transición de un requerimiento ligado a la solicitud
    public class TintaSolicitudTransicionDto
    {
        public int? idRequerimiento { get; set; }

        public int? idEstadoEsperado { get; set; }

        public int? idEstadoNuevo { get; set; }

        public int? idEstadoPrevio { get; set; }

        public List<TintaRequerimientoEventoDto>? eventos { get; set; }
    }
}
