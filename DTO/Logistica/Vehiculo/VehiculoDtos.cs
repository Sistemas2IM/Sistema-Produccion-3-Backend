namespace Sistema_Produccion_3_Backend.DTO.Logistica.Vehiculo
{
    public class VehiculoDto
    {
        public int idVehiculo { get; set; }
        public string codigo { get; set; } = "";
        public string placa { get; set; } = "";
        public string? tipo { get; set; }
        public decimal capacidadKg { get; set; }
        public decimal? capacidadTanqueGal { get; set; }
        public bool restringido { get; set; }
        public bool activo { get; set; }
        public string registradoPor { get; set; } = "";
        public string? nombreRegistradoPor { get; set; }
        public DateTime fechaRegistro { get; set; }
        public string? actualizadoPor { get; set; }
        public string? nombreActualizadoPor { get; set; }
        public DateTime? fechaActualizacion { get; set; }
    }

    /// <summary>Alta. El servidor fija registradoPor, fechaRegistro y activo = true.</summary>
    public class AddVehiculoDto
    {
        public string? codigo { get; set; }
        public string? placa { get; set; }
        public string? tipo { get; set; }
        public decimal capacidadKg { get; set; }
        public decimal? capacidadTanqueGal { get; set; }
        public bool restringido { get; set; }
    }

    /// <summary>Edición completa. activo es opcional: si falta, no cambia. Dar de baja = activo false.</summary>
    public class UpdateVehiculoDto
    {
        public string? codigo { get; set; }
        public string? placa { get; set; }
        public string? tipo { get; set; }
        public decimal capacidadKg { get; set; }
        public decimal? capacidadTanqueGal { get; set; }
        public bool restringido { get; set; }
        public bool? activo { get; set; }
    }

    public class VehiculoCreateResponseDTO
    {
        public int idVehiculo { get; set; }
        public string message { get; set; } = "";
    }
}
