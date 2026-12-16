namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Entrega de tinta del lote a la máquina; no mueve existencia (T27)
    public class AddTintaEntregaDto
    {
        public int? idRequerimiento { get; set; }

        public int? idEstadoRequerimientoEsperado { get; set; }

        public int? idEstadoRequerimientoNuevo { get; set; }

        public int? idLote { get; set; }

        public decimal? cantidad { get; set; }

        // Máquina a la que se entrega en ese momento (foto)
        public int? idMaquina { get; set; }

        public List<TintaRequerimientoEventoDto>? eventos { get; set; }

        public string? usuario { get; set; }
    }

    // Confirmación de lo recibido en máquina; aquí baja la existencia del lote (T28)
    public class RecepcionTintaEntregaDto
    {
        public int? idEstadoRequerimientoEsperado { get; set; }

        public int? idEstadoRequerimientoNuevo { get; set; }

        public decimal? cantidadRecibida { get; set; }

        public List<TintaMovimientoDto>? movimientos { get; set; }

        public List<TintaRequerimientoEventoDto>? eventos { get; set; }

        public string? usuario { get; set; }
    }
}
