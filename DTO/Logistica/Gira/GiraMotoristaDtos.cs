namespace Sistema_Produccion_3_Backend.DTO.Logistica.Gira
{
    /// <summary>Gira en curso del motorista: el detalle de giraRuta (sin bitácora) y lo que usa la app en ruta.</summary>
    public class GiraMotoristaDto : GiraRutaDto
    {
        public string? placa { get; set; }
        public decimal? capacidadTanqueGal { get; set; }
        /// <summary>Último kilometraje registrado del vehículo en otra gira. null si no tiene.</summary>
        public int? ultimoKm { get; set; }
        public List<IncidenciaGiraResumenDto> incidencias { get; set; } = new();
    }

    public class IncidenciaGiraResumenDto
    {
        public int idIncidencia { get; set; }
        public int? idGiraGestion { get; set; }
        public int idTipoIncidencia { get; set; }
        public string? nombreTipoIncidencia { get; set; }
        public string? descripcion { get; set; }
        public int idEstado { get; set; }
        public DateTime fechaRegistro { get; set; }
    }

    /// <summary>Próximas y anteriores del motorista.</summary>
    public class GiraMotoristaListaDto
    {
        public int idGira { get; set; }
        public DateOnly fechaGira { get; set; }
        public string horaSalida { get; set; } = "";
        public string? zona { get; set; }
        public string? codigoVehiculo { get; set; }
        public string? placa { get; set; }
        public int idEstado { get; set; }
        public string? nombreEstado { get; set; }
        public int cantidadGestiones { get; set; }
        /// <summary>Suma de los documentos de las entregas completas. Una parcial cuenta cuando se entrega su saldo.</summary>
        public decimal totalEntregado { get; set; }
    }
}
