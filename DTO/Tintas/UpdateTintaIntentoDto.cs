namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Edición o envío de un intento en Borrador: mismo cuerpo que T21 más el estado esperado del intento (T22)
    public class UpdateTintaIntentoDto : AddTintaIntentoDto
    {
        // Estado que el frontend cree que tiene el intento (48 Borrador); si es otro se responde 409
        public int? idEstadoEsperado { get; set; }
    }
}
