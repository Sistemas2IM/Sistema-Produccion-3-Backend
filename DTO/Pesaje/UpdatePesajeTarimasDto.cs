namespace Sistema_Produccion_3_Backend.DTO.Pesaje
{
    // Se aplica solo a la tarima indicada (debe ser de la transferencia y no estar cancelada); los campos que no vienen no se tocan
    public class UpdatePesajeTarimasDto
    {
        // Obligatorio
        public int? idPesaje { get; set; }

        public string? estado { get; set; }

        public int? reimpresiones { get; set; }
    }
}
