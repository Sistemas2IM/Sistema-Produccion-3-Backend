namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Alta de uno o varios requerimientos en una transacción (T15)
    public class AddTintaRequerimientoBatchDto
    {
        // Usuario que crea los requerimientos
        public string? usuario { get; set; }

        public List<AddTintaRequerimientoDto>? requerimientos { get; set; }
    }

    public class AddTintaRequerimientoDto
    {
        public int? oF { get; set; }

        public int? idProceso { get; set; }

        public int? idColor { get; set; }

        public int? idReferencia { get; set; }

        public decimal? coberturaPorcentaje { get; set; }

        public decimal? cantidadEstimada { get; set; }

        public string? formulador { get; set; }

        // Comentario del evento de creación en la bitácora
        public string? comentarioEvento { get; set; }
    }
}
