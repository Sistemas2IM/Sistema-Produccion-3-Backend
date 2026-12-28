namespace Sistema_Produccion_3_Backend.DTO.Pesaje
{
    public class PesajeTarimasActualizadasDto
    {
        public int idTransferencia { get; set; }

        public int idPesaje { get; set; }

        public int tarimasActualizadas { get; set; }

        public string mensaje { get; set; } = null!;
    }
}
