namespace Sistema_Produccion_3_Backend.DTO.Pesaje
{
    public class FinalizarPesajeLoteDto
    {
        // Operador que finaliza (el que desbloqueó la pantalla con PIN)
        public string? user { get; set; }

        // Transferencia que se está pesando; un lote puede tener varias (una por OF)
        public int? idTransferencia { get; set; }

        public int? idMotivoFinalizacion { get; set; }

        public string? comentarioFinalizacion { get; set; }
    }
}
