namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Reserva o liberación de un sobrante (T31)
    public class ReservaTintaSobranteDto
    {
        // Requerimiento donde se escriben los eventos
        public int? idRequerimiento { get; set; }

        // Reserva que el frontend cree que tiene el sobrante (null = libre); si es otra se responde 409
        public int? idRequerimientoReservaEsperado { get; set; }

        // Nueva reserva; null libera el sobrante
        public int? idRequerimientoReserva { get; set; }

        public List<TintaRequerimientoEventoDto>? eventos { get; set; }

        public string? usuario { get; set; }
    }

    // Desecho de todo o parte de un sobrante (T33)
    public class DesechoTintaSobranteDto
    {
        // Gramos en negativo, como cualquier movimiento de desecho
        public decimal? cantidad { get; set; }

        public int? idMotivoDesecho { get; set; }

        public string? motivo { get; set; }

        // true quita la reserva del sobrante
        public bool? quitarReserva { get; set; }

        public string? usuario { get; set; }
    }

    // Corrección de ubicación, vencimiento y medición; reemplaza los cinco campos (T32)
    public class UpdateTintaSobranteDto
    {
        public string? ubicacion { get; set; }

        public DateOnly? fechaVencimiento { get; set; }

        public decimal? cieL { get; set; }

        public decimal? cieA { get; set; }

        public decimal? cieB { get; set; }

        public string? usuario { get; set; }
    }
}
