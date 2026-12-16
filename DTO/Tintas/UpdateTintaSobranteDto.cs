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

}
