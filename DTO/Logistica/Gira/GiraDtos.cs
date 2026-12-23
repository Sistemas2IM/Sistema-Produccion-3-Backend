using Sistema_Produccion_3_Backend.DTO.Logistica.Gestion;

namespace Sistema_Produccion_3_Backend.DTO.Logistica.Gira
{
    /// <summary>Lista (get). Columnas de giraRuta + nombres resueltos y totales de sus gestiones. Horas en "HH:mm".</summary>
    public class GiraRutaListaDto
    {
        public int idGira { get; set; }
        /// <summary>El idGira como texto.</summary>
        public string codigo { get; set; } = "";
        public DateOnly fechaGira { get; set; }
        public string horaSalida { get; set; } = "";
        public string? horaRetorno { get; set; }
        public string motorista { get; set; } = "";
        public string? nombreMotorista { get; set; }
        public int idVehiculo { get; set; }
        public string? codigoVehiculo { get; set; }
        public decimal capacidadKg { get; set; }
        public string? zona { get; set; }
        public decimal fondoCajaChica { get; set; }
        public DateTime? fechaCarga { get; set; }
        public string? cargadoPor { get; set; }
        public DateTime? fechaArranque { get; set; }
        public int? kmInicial { get; set; }
        public decimal? galonesSalida { get; set; }
        public decimal? montoCombustibleSalida { get; set; }
        public decimal? nivelCombustibleSalida { get; set; }
        public DateTime? fechaSalidaReal { get; set; }
        public string? salidaAutorizadaPor { get; set; }
        public string? observacionDocumentos { get; set; }
        public DateTime? fechaRetornoReal { get; set; }
        public int? kmFinal { get; set; }
        public decimal? galonesRetorno { get; set; }
        public decimal? montoCombustibleRetorno { get; set; }
        public decimal? nivelCombustibleRetorno { get; set; }
        public bool pasarPendientes { get; set; }
        public int idEstado { get; set; }
        public string? nombreEstado { get; set; }
        public int tipoReporte { get; set; }
        public int cantidadGestiones { get; set; }
        public decimal cargaKg { get; set; }
        public decimal porCobrar { get; set; }
        /// <summary>Paradas realizadas en las que se cobró un monto distinto al esperado.</summary>
        public int cantidadDiferencias { get; set; }
        public string registradoPor { get; set; } = "";
        public DateTime fechaRegistro { get; set; }
        public string? actualizadoPor { get; set; }
        public DateTime? fechaActualizacion { get; set; }
        public bool cancelado { get; set; }
        public bool archivado { get; set; }
    }

    /// <summary>Detalle (get/{id}).</summary>
    public class GiraRutaDto : GiraRutaListaDto
    {
        public List<ParadaGiraDto> paradas { get; set; } = new();
        public List<RevisionVehiculoDto> revisiones { get; set; } = new();
        public List<GastoGiraDto> gastos { get; set; } = new();
        public LiquidacionGiraDto? liquidacion { get; set; }
        public int cantidadIncidencias { get; set; }
        /// <summary>Vacía si el usuario no tiene el permiso ver_logs.</summary>
        public List<BitacoraGiraDto> bitacora { get; set; } = new();
    }

    /// <summary>Parada (giraGestion) con su gestión.</summary>
    public class ParadaGiraDto
    {
        public int idGiraGestion { get; set; }
        public int idGira { get; set; }
        public int idGestion { get; set; }
        public string codigoGestion { get; set; } = "";
        public short orden { get; set; }
        public int idEstado { get; set; }
        public string? nombreEstado { get; set; }
        public int tipoReporte { get; set; }
        public bool cargada { get; set; }
        public bool documentoFaltante { get; set; }
        public DateTime? fechaLlegada { get; set; }
        public decimal? latitudLlegada { get; set; }
        public decimal? longitudLlegada { get; set; }
        public int? distanciaMetros { get; set; }
        public bool documentoVerificado { get; set; }
        public string? nombreReceptor { get; set; }
        public int? idMotivoNoRealizada { get; set; }
        public string? nombreMotivoNoRealizada { get; set; }
        public bool entregaParcial { get; set; }
        public string? formaCobro { get; set; }
        public decimal? montoCobrado { get; set; }
        public decimal? montoPagado { get; set; }
        public string? numeroDocumentoValor { get; set; }
        public DateOnly? fechaPagoQuedan { get; set; }
        public DateTime? fechaResultado { get; set; }
        public string? comentarioResultado { get; set; }
        public string registradoPor { get; set; } = "";
        public DateTime fechaRegistro { get; set; }
        public string? actualizadoPor { get; set; }
        public DateTime? fechaActualizacion { get; set; }
        public GestionLogisticaListaDto? gestion { get; set; }
    }

    public class RevisionVehiculoDto
    {
        public int idRevision { get; set; }
        public int idGira { get; set; }
        public int idItem { get; set; }
        public string? nombreItem { get; set; }
        public bool correcto { get; set; }
        public string? observacion { get; set; }
    }

    public class GastoGiraDto
    {
        public int idGasto { get; set; }
        public int idGira { get; set; }
        public string concepto { get; set; } = "";
        public decimal monto { get; set; }
        public string registradoPor { get; set; } = "";
        public DateTime fechaRegistro { get; set; }
    }

    public class LiquidacionGiraDto
    {
        public int idGira { get; set; }
        public decimal? efectivoRecibido { get; set; }
        public short? chequesRecibidos { get; set; }
        public short? quedanRecibidos { get; set; }
        public bool valoresRecibidos { get; set; }
        public string? recibidoPor { get; set; }
        public DateTime? fechaRecepcion { get; set; }
        public string? revisadoPor { get; set; }
        public DateTime? fechaRevision { get; set; }
        public string? autorizadoPor { get; set; }
        public DateTime? fechaAutorizacion { get; set; }
        public string? comentario { get; set; }
        public string registradoPor { get; set; } = "";
        public DateTime fechaRegistro { get; set; }
        public string? actualizadoPor { get; set; }
        public DateTime? fechaActualizacion { get; set; }
    }

    public class BitacoraGiraDto
    {
        public int idEvento { get; set; }
        public int idGira { get; set; }
        public int? idGiraGestion { get; set; }
        public int? idIncidencia { get; set; }
        public int idTipoEvento { get; set; }
        public string? nombreTipoEvento { get; set; }
        public string? comentario { get; set; }
        public int? estadoAnterior { get; set; }
        public int? estadoNuevo { get; set; }
        public string usuario { get; set; } = "";
        public string? nombreUsuario { get; set; }
        public DateTime fecha { get; set; }
    }

    public class FiltroGirasDto
    {
        /// <summary>Rango por fechaGira, ambos extremos incluidos.</summary>
        public DateOnly? desde { get; set; }
        public DateOnly? hasta { get; set; }
        public int? idEstado { get; set; }
        public string? motorista { get; set; }
    }

    /// <summary>Datos editables de la gira. Estado, usuarios y fechas de registro los fija el servidor.</summary>
    public class GuardarGiraRutaDto
    {
        public DateOnly? fechaGira { get; set; }
        public string? horaSalida { get; set; }
        public string? horaRetorno { get; set; }
        public string? motorista { get; set; }
        public int idVehiculo { get; set; }
        public string? zona { get; set; }
        /// <summary>null = 0.</summary>
        public decimal? fondoCajaChica { get; set; }
    }

    public class AddGiraRutaDto : GuardarGiraRutaDto
    {
        /// <summary>Gestiones pendientes, en el orden de visita. Opcional.</summary>
        public List<int>? idsGestion { get; set; }
    }

    public class UpdateGiraRutaDto : GuardarGiraRutaDto
    {
    }

    /// <summary>Lista completa de gestiones en el orden de visita. Las que no vengan se quitan de la gira.</summary>
    public class ParadasGiraInputDto
    {
        public List<int>? idsGestion { get; set; }
    }

    public class CancelarGiraDto
    {
        public string? motivo { get; set; }
    }

    public class GiraCreateResponseDTO
    {
        public int idGira { get; set; }
        public string codigo { get; set; } = "";
        public string message { get; set; } = "";
    }

    public class ConfirmarGiraResponseDTO
    {
        public string message { get; set; } = "";
        /// <summary>No impiden confirmar; se muestran al usuario.</summary>
        public List<string> avisos { get; set; } = new();
    }
}
