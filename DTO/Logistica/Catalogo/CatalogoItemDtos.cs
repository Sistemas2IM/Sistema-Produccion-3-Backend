namespace Sistema_Produccion_3_Backend.DTO.Logistica.Catalogo
{
    /// <summary>
    /// Alta en POST catalogoLogistica/post/{catalogo}.
    /// orden: solo checklist (si falta, va al final). idTipoGestion: obligatorio en subtipos.
    /// </summary>
    public class AddCatalogoItemDto
    {
        public string? nombre { get; set; }
        public short? orden { get; set; }
        public int? idTipoGestion { get; set; }
    }

    /// <summary>Edición en PUT catalogoLogistica/put/{catalogo}/{id}. activo y orden son opcionales: si faltan, no cambian.</summary>
    public class UpdateCatalogoItemDto
    {
        public string? nombre { get; set; }
        public bool? activo { get; set; }
        public short? orden { get; set; }
    }

    public class CatalogoCreateResponseDTO
    {
        public int id { get; set; }
        public string message { get; set; } = "";
    }

    /// <summary>Franja de PUT restriccionCirculacion/put. diaSemana 0 = domingo … 6 = sábado; horas "HH:mm".</summary>
    public class RestriccionFranjaDto
    {
        public int diaSemana { get; set; }
        public string? horaInicio { get; set; }
        public string? horaFin { get; set; }
        public bool? activo { get; set; }
    }

    public class ParametroValorDto
    {
        public string? clave { get; set; }
        public string? valor { get; set; }
    }
}
