namespace Sistema_Produccion_3_Backend.DTO.Logistica.Gira
{
    /// <summary>Datos que manda el teléfono en cada registro.</summary>
    public abstract class RegistroDispositivoDto
    {
        /// <summary>Lo genera el teléfono una vez por registro; si reintenta, envía el mismo.</summary>
        public Guid? uuidDispositivo { get; set; }
        /// <summary>Hora local en que ocurrió, para lo que se envía después por falta de señal.</summary>
        public DateTime? fechaDispositivo { get; set; }
    }

    public class ConfirmarCargaDto : RegistroDispositivoDto
    {
        /// <summary>idGiraGestion de las paradas revisadas. Deben venir todas.</summary>
        public List<int>? idsParadaCargada { get; set; }
    }

    public class ArranqueDto : RegistroDispositivoDto
    {
        public int? kmInicial { get; set; }
        /// <summary>null = 0: no cargó combustible.</summary>
        public decimal? galonesSalida { get; set; }
        public decimal? montoCombustibleSalida { get; set; }
        /// <summary>0 a 100 %.</summary>
        public decimal? nivelCombustibleSalida { get; set; }
    }

    public class LlegadaDto : RegistroDispositivoDto
    {
        public decimal? latitud { get; set; }
        public decimal? longitud { get; set; }
    }

    public class VerificarDocumentoDto : RegistroDispositivoDto
    {
        public string? codigo { get; set; }
    }

    public class ResultadoParadaDto : RegistroDispositivoDto
    {
        public bool? realizada { get; set; }
        /// <summary>Obligatorio si la evidencia es la firma.</summary>
        public string? nombreReceptor { get; set; }
        /// <summary>Efectivo, Cheque, Transferencia, Quedan o Crédito no cobrado. Solo entregas y cobros.</summary>
        public string? formaCobro { get; set; }
        public decimal? montoCobrado { get; set; }
        public decimal? montoPagado { get; set; }
        /// <summary>Número de cheque, transferencia, quedan, factura o comprobante.</summary>
        public string? numeroDocumentoValor { get; set; }
        public DateOnly? fechaPagoQuedan { get; set; }
        /// <summary>Solo entregas. Crea la gestión del saldo.</summary>
        public bool entregaParcial { get; set; }
        /// <summary>Obligatorio si no se realizó.</summary>
        public int? idMotivoNoRealizada { get; set; }
        public string? comentarioResultado { get; set; }
    }

    public class AddGastoGiraDto : RegistroDispositivoDto
    {
        public int idConcepto { get; set; }
        /// <summary>Obligatoria en el concepto Otro.</summary>
        public string? descripcion { get; set; }
        public decimal? monto { get; set; }
    }

    public class AddIncidenciaGiraDto : RegistroDispositivoDto
    {
        /// <summary>null = toda la gira.</summary>
        public int? idGiraGestion { get; set; }
        public int idTipoIncidencia { get; set; }
        /// <summary>Obligatoria en el tipo Otro.</summary>
        public string? descripcion { get; set; }
    }

    public class PasarPendientesDto
    {
        public bool? pasarPendientes { get; set; }
    }

    public class CierreGiraDto : RegistroDispositivoDto
    {
        public int? kmFinal { get; set; }
        public decimal? galonesRetorno { get; set; }
        public decimal? montoCombustibleRetorno { get; set; }
        public decimal? nivelCombustibleRetorno { get; set; }
        /// <summary>true: las no realizadas vuelven a Pendiente. null conserva lo que ya tenía la gira.</summary>
        public bool? pasarPendientes { get; set; }
    }
}
