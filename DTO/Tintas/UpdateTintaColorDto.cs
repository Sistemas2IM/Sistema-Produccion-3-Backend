namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Mismos campos del alta más activo; el usuario queda como actualizadoPor
    public class UpdateTintaColorDto : AddTintaColorDto
    {
        public bool? activo { get; set; }
    }
}
