namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Receta con todas sus versiones y las OF donde se usó, para DetalleRecetaModal (T19)
    public class TintaRecetaDetalleDto
    {
        public int idReceta { get; set; }

        public string codigo { get; set; } = null!;

        public bool activa { get; set; }

        public TintaRequerimientoColorDto color { get; set; } = null!;

        // De la más nueva a la más antigua
        public List<TintaRecetaVersionDetalleDto> versiones { get; set; } = new();

        public List<TintaRecetaOfDto> ofs { get; set; } = new();
    }

    public class TintaRecetaVersionDetalleDto
    {
        public int idRecetaVersion { get; set; }

        public int numero { get; set; }

        public bool activa { get; set; }

        // Las versiones migradas pueden traerlo en null
        public string? idMaterial { get; set; }

        public string? nombreMaterial { get; set; }

        public decimal? cieL { get; set; }

        public decimal? cieA { get; set; }

        public decimal? cieB { get; set; }

        public string? nota { get; set; }

        public string? registradoPor { get; set; }

        public string? nombreRegistradoPor { get; set; }

        public DateTime fechaRegistro { get; set; }

        // Intento aprobado que generó la versión; null en las migradas
        public TintaRecetaIntentoOrigenDto? intentoOrigen { get; set; }

        public List<TintaDetalleRecetaComponenteDto> componentes { get; set; } = new();
    }

    public class TintaRecetaIntentoOrigenDto
    {
        public int idIntento { get; set; }

        public int idRequerimiento { get; set; }

        public int oF { get; set; }

        public decimal? deltaE { get; set; }

        public string? formulador { get; set; }

        public string? nombreFormulador { get; set; }

        public string? evaluadoPor { get; set; }

        public string? nombreEvaluadoPor { get; set; }
    }

    public class TintaRecetaOfDto
    {
        public int idRequerimiento { get; set; }

        public int oF { get; set; }

        public string? clienteOf { get; set; }

        public string? productoOf { get; set; }

        public int? idRecetaVersion { get; set; }

        public int? numeroVersion { get; set; }

        public int idEstado { get; set; }

        public string? nombreEstado { get; set; }

        public DateTime fechaRegistro { get; set; }
    }
}
