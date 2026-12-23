namespace Sistema_Produccion_3_Backend.DTO.Pesaje
{
    // Se aplica a todas las tarimas no canceladas de la transferencia; los campos que no vienen no se tocan
    public class UpdatePesajeTarimasDto
    {
        public string? estado { get; set; }

        public int? reimpresiones { get; set; }
    }
}
