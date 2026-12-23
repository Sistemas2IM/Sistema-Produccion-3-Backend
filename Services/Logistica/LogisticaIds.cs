namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    // IDs de catálogo verificados en DESARROLLO_NEXO_DB el 18/12/2026 (estadosReporte, tipoReporte,
    // tipoEventoBitacora, subModulo, permisoTipo). Si cambian en la base, se cambian aquí.

    public static class TipoReporteLogistica
    {
        public const int Gira = 19;
        public const int Gestion = 20;
        public const int Parada = 21;
        public const int Incidencia = 22;
    }

    public static class EstadoGira
    {
        public const int Borrador = 56;
        public const int Asignada = 57;
        public const int EnRuta = 58;
        public const int PendienteLiquidacion = 59;
        public const int EnRevision = 60;
        public const int Cerrada = 61;
        public const int Cancelada = 62;
    }

    public static class EstadoGestion
    {
        public const int Pendiente = 63;
        public const int Asignada = 64;
        public const int Realizada = 65;
        public const int NoRealizada = 66;
        public const int Cancelada = 67;
    }

    public static class EstadoParada
    {
        public const int Programada = 68;
        public const int EnElPunto = 69;
        public const int Realizada = 70;
        public const int NoRealizada = 71;
    }

    public static class EstadoIncidencia
    {
        public const int Abierta = 72;
        public const int EnSeguimiento = 73;
        public const int Cerrada = 74;
    }

    public static class EventoBitacoraLogistica
    {
        public const int Creacion = 1;
        public const int CambioEstado = 2;
        public const int Comentario = 4;
        public const int Cierre = 8;
        public const int GestionAgregada = 20;
        public const int GestionQuitada = 21;
        public const int Reprogramacion = 22;
        public const int CargaConfirmada = 23;
        public const int SalidaAutorizada = 24;
        public const int IncidenciaRegistrada = 25;
        public const int ValoresRecibidos = 26;
        public const int ArranqueRegistrado = 27;
        public const int LlegadaPunto = 28;
        public const int GastoRegistrado = 29;
        public const int RetornoRegistrado = 30;
        public const int DocumentoVerificado = 31;
        public const int ResultadoParada = 32;
        public const int LiquidacionRevisada = 33;
        public const int LiquidacionAutorizada = 34;
        public const int GestionReintentada = 35;
    }

    /// <summary>Valores permitidos por los CHECK de gestionLogistica (CK_GESTION_*). Comparación sin mayúsculas, como la base.</summary>
    public static class ValoresGestion
    {
        public const string SalidaGira = "Gira";
        public const string PagoContado = "Contado contra entrega";
        public const string PagoEnSitio = "Pagar en sitio";
        public const string PagoCredito = "Crédito";
        // giraGestion.formaCobro (CK_GIRA_GESTION_FORMA_COBRO)
        public const string CobroEfectivo = "Efectivo";
        public const string CobroCheque = "Cheque";
        public const string CobroTransferencia = "Transferencia";
        public const string CobroQuedan = "Quedan";
        public const string CobroCredito = "Crédito no cobrado";
        public static readonly string[] FormasCobro = { CobroEfectivo, CobroCheque, CobroTransferencia, CobroQuedan, CobroCredito };
        public const string FormaCheque = "Cheque";
        public const string FormaCajaChica = "Caja chica";
        public static readonly string[] ModalidadesSalida = { "Gira", "Retiro en planta", "Exportación", "Traslado a bodega" };
        public static readonly string[] ModalidadesPago = { "Contado contra entrega", "Crédito", "Sin cobro", "Pagar en sitio", "Sin costo" };
        public static readonly string[] FormasPago = { "Cheque", "Caja chica" };
        public static readonly string[] AccionesQuedan = { "Entregar", "Retirar" };
    }

    /// <summary>tipoGestionLogistica: solo los que tienen reglas de cobro o pago en la gira.</summary>
    public static class TipoGestion
    {
        public const int Entrega = 1;
        public const int Cobro = 2;
        public const int Compra = 3;
        public const int Tramite = 4;
        public const int Mantenimiento = 5;
        public const int Traslado = 6;
    }

    /// <summary>subtipoGestionLogistica con reglas propias.</summary>
    public static class SubtipoGestion
    {
        public const int ContraQuedan = 2;
        public const int Remesa = 6;
        public const int TramiteQuedan = 7;
        public const int Permiso = 8;
    }

    /// <summary>tipoIncidenciaLogistica con reglas propias: 6 lo registra portería; 8 pide descripción.</summary>
    public static class TipoIncidencia
    {
        public const int FallaVehiculo = 6;
        public const int Otro = 8;
    }

    /// <summary>conceptoGasto con reglas propias.</summary>
    public static class ConceptoGasto
    {
        public const int Otro = 5;
    }

    /// <summary>ObjType de SAP B1 que puede llevar una gestión y su tabla de cabecera.</summary>
    public static class DocumentoSapLogistica
    {
        public static readonly IReadOnlyDictionary<int, string> Tablas = new Dictionary<int, string>
        {
            [13] = "OINV",          // Factura (CCF, FAC, FAE)
            [15] = "ODLN",          // Nota de remisión (entrega)
            [22] = "OPOR",          // Orden de compra
            [67] = "OWTR",          // Transferencia de stock
            [1250000001] = "OWTQ"   // Solicitud de traslado
        };
    }

    public static class SubModuloLogistica
    {
        public const int GirasRuta = 29;
        public const int Gestiones = 52;
        public const int Traslados = 53;
        public const int Incidencias = 55;
        public const int Vehiculos = 56;
        public const int RutaMotorista = 57;
        public const int Porteria = 58;
    }

    /// <summary>Claves de permisoTipo. La misma clave se repite entre submódulos: úsala junto con su submódulo.</summary>
    public static class PermisoLogistica
    {
        // 29 Giras de ruta
        public const string ConfirmarGira = "confirmar_gira";
        public const string CancelarGira = "cancelar_gira";
        public const string RecibirValores = "recibir_valores";
        public const string RevisarLiquidacion = "revisar_liquidacion";
        public const string AutorizarLiquidacion = "autorizar_liquidacion";
        public const string ReintentarGestion = "reintentar_gestion";
        // 52 Gestiones
        public const string CancelarGestion = "cancelar_gestion";
        public const string CapturaManual = "captura_manual";
        // 53 Traslados
        public const string Planificar = "planificar";
        // 55 Incidencias
        public const string GestionarEstado = "gestionar_estado";
        // 56 Vehículos
        public const string ConfigurarRestriccion = "configurar_restriccion";
        // 57 Ruta del motorista
        public const string RegistrarResultado = "registrar_resultado";
        public const string PasarSiguienteGira = "pasar_siguiente_gira";
        // 58 Portería
        public const string AutorizarSalida = "autorizar_salida";
        // Comunes (29, 52, 55)
        public const string VerLogs = "ver_logs";
        public const string VerAnexos = "ver_anexos";
        public const string ImprimirDocumentos = "imprimir_documentos";
        public const string Exportar = "exportar";
    }
}
