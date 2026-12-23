namespace Sistema_Produccion_3_Backend.DTO.Logistica.Gestion
{
    /// <summary>Franja de atención de una gestión. Horas en "HH:mm"; diaSemana 0 = domingo.</summary>
    public class HorarioGestionDto
    {
        public int diaSemana { get; set; }
        public string horaInicio { get; set; } = "";
        public string horaFin { get; set; } = "";
    }

    /// <summary>Parada vigente: la gestión está en una gira que no fue cancelada.</summary>
    public class ParadaActualDto
    {
        public int idGira { get; set; }
        public int idGiraGestion { get; set; }
    }

    /// <summary>Lista (get, get/pendientes). Columnas de gestionLogistica + nombres resueltos y derivados.</summary>
    public class GestionLogisticaListaDto
    {
        public int idGestion { get; set; }
        /// <summary>Prefijo del tipo + idGestion (DSP-15). Se calcula, no se guarda.</summary>
        public string codigo { get; set; } = "";
        public int idTipoGestion { get; set; }
        public string? nombreTipoGestion { get; set; }
        public int? idSubtipo { get; set; }
        public string? nombreSubtipo { get; set; }
        public string modalidadSalida { get; set; } = "";
        public int? sapObjType { get; set; }
        public int? sapDocEntry { get; set; }
        public string? sapCardCode { get; set; }
        public string? tipoDocumento { get; set; }
        public string? numeroDocumento { get; set; }
        public bool capturaManual { get; set; }
        public string destinatario { get; set; } = "";
        public string? direccion { get; set; }
        public decimal? latitud { get; set; }
        public decimal? longitud { get; set; }
        public string? contacto { get; set; }
        public string? telefonoContacto { get; set; }
        public DateOnly? fechaCompromiso { get; set; }
        public string? detalle { get; set; }
        public string? instrucciones { get; set; }
        public decimal? pesoKg { get; set; }
        public string? bultos { get; set; }
        public decimal? montoDocumento { get; set; }
        public string? modalidadPago { get; set; }
        public short? plazoCreditoDias { get; set; }
        public decimal? montoCobrar { get; set; }
        public bool aceptaEfectivo { get; set; }
        public bool aceptaCheque { get; set; }
        public bool aceptaTransferencia { get; set; }
        public bool? esperaQuedan { get; set; }
        public decimal? montoPagar { get; set; }
        public string? formaPago { get; set; }
        public string? accionQuedan { get; set; }
        public int? idVehiculoMantenimiento { get; set; }
        public string? codigoVehiculoMantenimiento { get; set; }
        public bool? vehiculoQuedaEnTaller { get; set; }
        public List<HorarioGestionDto> horario { get; set; } = new();
        public int idEstado { get; set; }
        public string? nombreEstado { get; set; }
        /// <summary>Días desde el registro mientras está Pendiente; 0 en otro estado.</summary>
        public int diasPendiente { get; set; }
        public ParadaActualDto? paradaActual { get; set; }
        public string registradoPor { get; set; } = "";
        public DateTime fechaRegistro { get; set; }
        public string? actualizadoPor { get; set; }
        public DateTime? fechaActualizacion { get; set; }
        public bool cancelado { get; set; }
        public bool archivado { get; set; }
    }

    /// <summary>Detalle (get/{id}): lo de la lista + entregas de PT, intentos anteriores y nombres de usuario.</summary>
    public class GestionLogisticaDto : GestionLogisticaListaDto
    {
        public string? nombreRegistradoPor { get; set; }
        public string? nombreActualizadoPor { get; set; }
        public List<EntregaPtGestionDto> entregasPt { get; set; } = new();
        public List<IntentoGestionDto> intentos { get; set; } = new();
    }

    public class EntregaPtGestionDto
    {
        public int idEntregaPt { get; set; }
        public int? oF { get; set; }
        public string? producto { get; set; }
        public decimal? cantidad { get; set; }
    }

    /// <summary>Paradas anteriores de la gestión en giras no canceladas (sin contar la vigente).</summary>
    public class IntentoGestionDto
    {
        public int idGira { get; set; }
        public DateOnly fechaGira { get; set; }
        public int idEstadoParada { get; set; }
        public string? motivo { get; set; }
    }

    /// <summary>Campos editables de una gestión (alta y edición). Estado, código, usuarios y fechas los fija el servidor.</summary>
    public class GuardarGestionLogisticaDto
    {
        public int idTipoGestion { get; set; }
        public int? idSubtipo { get; set; }
        public int? sapObjType { get; set; }
        public int? sapDocEntry { get; set; }
        public string? sapCardCode { get; set; }
        public string? tipoDocumento { get; set; }
        public string? numeroDocumento { get; set; }
        public bool capturaManual { get; set; }
        public string? destinatario { get; set; }
        public string? direccion { get; set; }
        public decimal? latitud { get; set; }
        public decimal? longitud { get; set; }
        public string? contacto { get; set; }
        public string? telefonoContacto { get; set; }
        public DateOnly? fechaCompromiso { get; set; }
        public string? detalle { get; set; }
        public string? instrucciones { get; set; }
        public decimal? pesoKg { get; set; }
        public string? bultos { get; set; }
        public decimal? montoDocumento { get; set; }
        public string? modalidadPago { get; set; }
        public short? plazoCreditoDias { get; set; }
        public decimal? montoCobrar { get; set; }
        public bool aceptaEfectivo { get; set; }
        public bool aceptaCheque { get; set; }
        public bool aceptaTransferencia { get; set; }
        public bool? esperaQuedan { get; set; }
        public decimal? montoPagar { get; set; }
        public string? formaPago { get; set; }
        public string? accionQuedan { get; set; }
        public int? idVehiculoMantenimiento { get; set; }
        public bool? vehiculoQuedaEnTaller { get; set; }
        /// <summary>Reemplaza todas las franjas. Vacío = sin horario.</summary>
        public List<HorarioGestionDto> horario { get; set; } = new();
        /// <summary>Opcional. null = no se tocan; lista (aunque vacía) = reemplaza las entregas ligadas.</summary>
        public List<EntregaPtGestionInputDto>? entregasPt { get; set; }
    }

    public class AddGestionLogisticaDto : GuardarGestionLogisticaDto
    {
        /// <summary>Gira (por defecto), Retiro en planta, Exportación o Traslado a bodega. No se cambia después.</summary>
        public string? modalidadSalida { get; set; }
    }

    public class UpdateGestionLogisticaDto : GuardarGestionLogisticaDto
    {
    }

    public class EntregaPtGestionInputDto
    {
        public int idEntregaPt { get; set; }
        public decimal? cantidad { get; set; }
    }

    public class GestionCreateResponseDTO
    {
        public int idGestion { get; set; }
        public string codigo { get; set; } = "";
        public string message { get; set; } = "";
    }

    public class CancelarGestionDto
    {
        public string? motivo { get; set; }
    }

    public class ReintentarGestionDto
    {
        /// <summary>null = conserva la que tenía.</summary>
        public DateOnly? fechaCompromiso { get; set; }
        public string? comentario { get; set; }
    }

    public class FiltroGestionesDto
    {
        public int? idEstado { get; set; }
        public int? idTipoGestion { get; set; }
        public string? modalidadSalida { get; set; }
        /// <summary>Fecha de registro desde (inclusive).</summary>
        public DateOnly? desde { get; set; }
        /// <summary>Fecha de registro hasta (inclusive).</summary>
        public DateOnly? hasta { get; set; }
        /// <summary>Busca en código, destinatario, número de documento y detalle.</summary>
        public string? texto { get; set; }
    }
}
