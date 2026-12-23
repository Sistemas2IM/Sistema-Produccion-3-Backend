namespace Sistema_Produccion_3_Backend.DTO.Logistica.Gira
{
    /// <summary>Gira del día para el vigilante.</summary>
    public class GiraPorteriaListaDto
    {
        public int idGira { get; set; }
        public DateOnly fechaGira { get; set; }
        public string horaSalida { get; set; } = "";
        public string motorista { get; set; } = "";
        public string? nombreMotorista { get; set; }
        public string? codigoVehiculo { get; set; }
        public string? placa { get; set; }
        public int idEstado { get; set; }
        public string? nombreEstado { get; set; }
        public int cantidadGestiones { get; set; }
        public bool tieneArranque { get; set; }
        public DateTime? fechaSalidaReal { get; set; }
        /// <summary>Minutos después de la hora programada (0 si salió a tiempo). null si no ha salido.</summary>
        public int? minutosAtraso { get; set; }
        public int cantidadFaltantes { get; set; }
        public int cantidadFallas { get; set; }
    }

    public class GiraPorteriaDto : GiraPorteriaListaDto
    {
        public int? kmInicial { get; set; }
        public string? observacionDocumentos { get; set; }
        /// <summary>Solo las paradas que llevan documento.</summary>
        public List<DocumentoPorteriaDto> documentos { get; set; } = new();
        public List<RevisionVehiculoDto> revisiones { get; set; } = new();
    }

    public class DocumentoPorteriaDto
    {
        public int idGiraGestion { get; set; }
        public string codigoGestion { get; set; } = "";
        public string? tipoDocumento { get; set; }
        public string? numeroDocumento { get; set; }
        public bool documentoFaltante { get; set; }
    }

    /// <summary>Campo "datos" (JSON) del formulario de autorización.</summary>
    public class AutorizarSalidaDto
    {
        /// <summary>idGiraGestion de las paradas cuyo documento no va en el vehículo.</summary>
        public List<int>? idsParadaSinDocumento { get; set; }
        /// <summary>Obligatoria si falta algún documento.</summary>
        public string? observacionDocumentos { get; set; }
        /// <summary>Un elemento por cada punto activo del checklist.</summary>
        public List<PuntoChecklistDto>? checklist { get; set; }
        /// <summary>Lo genera el teléfono una vez por autorización; si reintenta, envía el mismo.</summary>
        public Guid? uuidDispositivo { get; set; }
    }

    public class PuntoChecklistDto
    {
        public int idItem { get; set; }
        public bool? correcto { get; set; }
        /// <summary>Obligatoria si el punto falla.</summary>
        public string? observacion { get; set; }
    }

    public class AutorizarSalidaResponseDTO
    {
        public string message { get; set; } = "";
        public DateTime fechaSalidaReal { get; set; }
        public int minutosAtraso { get; set; }
        public List<int> idsIncidencia { get; set; } = new();
    }
}
