namespace Sistema_Produccion_3_Backend.DTO.Logistica.Gira
{
    /// <summary>Lo que debe entregar el motorista contra lo que recibió caja.</summary>
    public class DetalleLiquidacionDto
    {
        /// <summary>Cabecera de la gira, como en la lista.</summary>
        public GiraRutaListaDto gira { get; set; } = null!;
        public List<ParadaGiraDto> paradas { get; set; } = new();
        public List<GastoGiraDto> gastos { get; set; } = new();
        public EsperadoLiquidacionDto esperado { get; set; } = null!;
        /// <summary>null hasta que se reciben los valores.</summary>
        public LiquidacionGiraDto? recibido { get; set; }
        /// <summary>Vacía si el usuario no tiene el permiso ver_logs.</summary>
        public List<BitacoraGiraDto> bitacora { get; set; } = new();
    }

    public class EsperadoLiquidacionDto
    {
        /// <summary>Cobrado en efectivo.</summary>
        public decimal efectivo { get; set; }
        public int cantidadCheques { get; set; }
        public int cantidadQuedan { get; set; }
        /// <summary>Pagado con caja chica en compras, trámites y mantenimientos.</summary>
        public decimal cajaChica { get; set; }
        public decimal gastos { get; set; }
        public decimal fondo { get; set; }
        /// <summary>Fondo menos caja chica y gastos. Negativo: hay que reponerle al motorista.</summary>
        public decimal sobrante { get; set; }
        /// <summary>Efectivo más sobrante. Negativo: el motorista no entrega efectivo y se le repone la diferencia.</summary>
        public decimal aEntregar { get; set; }
        public List<DocumentoValorDto> documentos { get; set; } = new();
        public List<DiferenciaCobroDto> diferencias { get; set; } = new();
        public int cantidadRealizadas { get; set; }
    }

    /// <summary>Cheque o quedan que debe traer el motorista.</summary>
    public class DocumentoValorDto
    {
        public string tipo { get; set; } = "";
        public int idGiraGestion { get; set; }
        public string codigoGestion { get; set; } = "";
        public string? destinatario { get; set; }
        public decimal? monto { get; set; }
        public string? numeroDocumentoValor { get; set; }
    }

    public class DiferenciaCobroDto
    {
        public int idGiraGestion { get; set; }
        public string codigoGestion { get; set; } = "";
        public decimal esperado { get; set; }
        public decimal cobrado { get; set; }
    }

    public class RecepcionValoresDto
    {
        public decimal? efectivoRecibido { get; set; }
        public short? chequesRecibidos { get; set; }
        public short? quedanRecibidos { get; set; }
        /// <summary>Obligatorio si lo recibido no coincide con lo esperado.</summary>
        public string? comentario { get; set; }
    }
}
