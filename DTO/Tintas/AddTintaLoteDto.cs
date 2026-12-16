namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Lote preparado con sus componentes pesados y movimientos; mueve el requerimiento (T25)
    public class AddTintaLoteDto
    {
        public int? idRequerimiento { get; set; }

        public int? idEstadoRequerimientoEsperado { get; set; }

        public int? idEstadoRequerimientoNuevo { get; set; }

        public TintaLoteDatosDto? lote { get; set; }

        public List<TintaLoteComponenteDatosDto>? componentes { get; set; }

        public List<TintaMovimientoDto>? movimientos { get; set; }

        public List<TintaRequerimientoEventoDto>? eventos { get; set; }

        public string? usuario { get; set; }
    }

    public class TintaLoteDatosDto
    {
        public int? idRecetaVersion { get; set; }

        public decimal? cantidadSugerida { get; set; }

        public decimal? cantidadPreparada { get; set; }

        public string? ubicacion { get; set; }

        public string? formulador { get; set; }
    }

    // Componente pesado: una tinta base o un sobrante reutilizado (exactamente uno)
    public class TintaLoteComponenteDatosDto
    {
        public int? idTintaBase { get; set; }

        public int? idSobrante { get; set; }

        public decimal? gramosCalculados { get; set; }

        public decimal? gramosReales { get; set; }
    }
}
