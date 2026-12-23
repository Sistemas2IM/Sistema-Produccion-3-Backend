namespace Sistema_Produccion_3_Backend.DTO.Logistica.Gestion
{
    /// <summary>Documento de SAP B1 encontrado por DocNum para ligarlo a una gestión.</summary>
    public class DocumentoSapLogisticaDto
    {
        public int objType { get; set; }
        public int docEntry { get; set; }
        /// <summary>DocNum, el número que ven los usuarios.</summary>
        public string numero { get; set; } = "";
        /// <summary>Nombre de la serie (CCF_2026, FAC_2026…).</summary>
        public string? serie { get; set; }
        public string? cardCode { get; set; }
        /// <summary>Socio de negocio; en traslados, "almacén origen → almacén destino".</summary>
        public string? cliente { get; set; }
        public decimal monto { get; set; }
        public string? moneda { get; set; }
        public DateTime? fecha { get; set; }
        /// <summary>Abierto, Cerrado o Cancelado.</summary>
        public string estado { get; set; } = "";
        /// <summary>Código de la gestión activa que ya tiene este documento (DSP-15), o null.</summary>
        public string? gestionVinculada { get; set; }
        public int? idGestionVinculada { get; set; }
    }
}
