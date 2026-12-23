namespace Sistema_Produccion_3_Backend.DTO.Logistica.Catalogo
{
    /// <summary>Respuesta de GET catalogoLogistica/get: todo lo que el escritorio y el móvil necesitan para trabajar.</summary>
    public class CatalogosLogisticaDto
    {
        public List<TipoGestionLogisticaDto> tiposGestion { get; set; } = new();
        public List<SubtipoGestionLogisticaDto> subtipos { get; set; } = new();
        public List<ConceptoGastoDto> conceptosGasto { get; set; } = new();
        public List<TipoIncidenciaLogisticaDto> tiposIncidencia { get; set; } = new();
        public List<MotivoNoRealizadaDto> motivosNoRealizada { get; set; } = new();
        public List<ChecklistVehiculoDto> checklist { get; set; } = new();
        public List<VehiculoCatalogoDto> vehiculos { get; set; } = new();
        public List<MotoristaDto> motoristas { get; set; } = new();
        public List<RestriccionCirculacionDto> restriccion { get; set; } = new();
        public List<ParametroLogisticaDto> parametros { get; set; } = new();
        public DateTime fechaConsulta { get; set; }
    }

    public class TipoGestionLogisticaDto
    {
        public int idTipoGestion { get; set; }
        public string nombre { get; set; } = "";
        public string? descripcion { get; set; }
        public string prefijo { get; set; } = "";
        public bool llevaPeso { get; set; }
        public bool permiteManual { get; set; }
        public bool activo { get; set; }
    }

    public class SubtipoGestionLogisticaDto
    {
        public int idSubtipo { get; set; }
        public int idTipoGestion { get; set; }
        public string nombre { get; set; } = "";
        public bool activo { get; set; }
    }

    public class ConceptoGastoDto
    {
        public int idConcepto { get; set; }
        public string nombre { get; set; } = "";
        public bool activo { get; set; }
    }

    public class TipoIncidenciaLogisticaDto
    {
        public int idTipoIncidencia { get; set; }
        public string nombre { get; set; } = "";
        public bool activo { get; set; }
    }

    public class MotivoNoRealizadaDto
    {
        public int idMotivo { get; set; }
        public string nombre { get; set; } = "";
        public bool activo { get; set; }
    }

    public class ChecklistVehiculoDto
    {
        public int idItem { get; set; }
        public string nombre { get; set; } = "";
        public short orden { get; set; }
        public bool activo { get; set; }
    }

    public class VehiculoCatalogoDto
    {
        public int idVehiculo { get; set; }
        public string codigo { get; set; } = "";
        public string placa { get; set; } = "";
        public string? tipo { get; set; }
        public decimal capacidadKg { get; set; }
        public decimal? capacidadTanqueGal { get; set; }
        public bool restringido { get; set; }
        public bool activo { get; set; }
    }

    public class MotoristaDto
    {
        public string user { get; set; } = "";
        public string nombre { get; set; } = "";
    }

    /// <summary>diaSemana: 0 = domingo … 6 = sábado. Horas en formato "HH:mm".</summary>
    public class RestriccionCirculacionDto
    {
        public int idRestriccion { get; set; }
        public int diaSemana { get; set; }
        public string horaInicio { get; set; } = "";
        public string horaFin { get; set; } = "";
        public bool activo { get; set; }
    }

    public class ParametroLogisticaDto
    {
        public string clave { get; set; } = "";
        public string valor { get; set; } = "";
        public string? descripcion { get; set; }
    }
}
