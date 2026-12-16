namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Cierre con la devolución pesada: devoluciones, sobrantes nuevos, desechos, asignación de consumo y estado Cerrada (T29)
    public class CierreTintaRequerimientoDto
    {
        public int? idEstadoEsperado { get; set; }

        // Debe ser 45 Cerrada
        public int? idEstadoNuevo { get; set; }

        public List<TintaDevolucionDatosDto>? devoluciones { get; set; }

        public List<TintaSobranteDatosDto>? sobrantes { get; set; }

        public List<TintaMovimientoDto>? movimientos { get; set; }

        public List<TintaAsignacionDatosDto>? asignaciones { get; set; }

        public List<TintaRequerimientoEventoDto>? eventos { get; set; }

        public string? usuario { get; set; }
    }

    // Utilizable: va a un sobrante (existente o nuevo por indiceSobrante). No utilizable: lleva motivo de desecho
    public class TintaDevolucionDatosDto
    {
        public int? idLote { get; set; }

        public decimal? cantidad { get; set; }

        public bool? utilizable { get; set; }

        public int? idSobrante { get; set; }

        public int? indiceSobrante { get; set; }

        public int? idMotivoDesecho { get; set; }
    }

    // Color, versión de receta y material se copian del lote de origen
    public class TintaSobranteDatosDto
    {
        public int? idLoteOrigen { get; set; }

        public string? ubicacion { get; set; }

        public decimal? cieL { get; set; }

        public decimal? cieA { get; set; }

        public decimal? cieB { get; set; }

        public DateOnly? fechaVencimiento { get; set; }
    }

    public class TintaAsignacionDatosDto
    {
        public int? idLote { get; set; }

        public decimal? cantidad { get; set; }

        // Texto libre mientras la decisión 31 no fije los métodos
        public string? metodo { get; set; }
    }
}
