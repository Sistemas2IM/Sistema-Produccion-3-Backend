namespace Sistema_Produccion_3_Backend.DTO.Logistica.Gira
{
    public class IncidenciaGiraListaDto
    {
        public int idIncidencia { get; set; }
        /// <summary>INC-{idIncidencia}.</summary>
        public string codigo { get; set; } = "";
        public int idGira { get; set; }
        public string codigoGira { get; set; } = "";
        /// <summary>null: la incidencia es de toda la gira.</summary>
        public int? idGiraGestion { get; set; }
        public string? codigoGestion { get; set; }
        public int idTipoIncidencia { get; set; }
        public string? nombreTipoIncidencia { get; set; }
        public string? descripcion { get; set; }
        public int idEstado { get; set; }
        public string? nombreEstado { get; set; }
        public string motorista { get; set; } = "";
        public string? nombreMotorista { get; set; }
        public string? codigoVehiculo { get; set; }
        public string registradoPor { get; set; } = "";
        public string? nombreRegistradoPor { get; set; }
        public DateTime fechaRegistro { get; set; }
        public string? actualizadoPor { get; set; }
        public DateTime? fechaActualizacion { get; set; }
    }

    public class IncidenciaGiraDto : IncidenciaGiraListaDto
    {
        /// <summary>Solo los eventos de esta incidencia. Vacía si el usuario no tiene ver_logs en Incidencias.</summary>
        public List<BitacoraGiraDto> bitacora { get; set; } = new();
    }

    public class FiltroIncidenciasDto
    {
        public int? idEstado { get; set; }
        public int? idTipoIncidencia { get; set; }
        public int? idGira { get; set; }
        /// <summary>Rango por fechaRegistro, ambos días incluidos.</summary>
        public DateOnly? desde { get; set; }
        public DateOnly? hasta { get; set; }
    }

    public class CambioEstadoIncidenciaDto
    {
        /// <summary>El mismo estado actual: solo agrega el comentario.</summary>
        public int? idEstadoNuevo { get; set; }
        public string? comentario { get; set; }
    }
}
