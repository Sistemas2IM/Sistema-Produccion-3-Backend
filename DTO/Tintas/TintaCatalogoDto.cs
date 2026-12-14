namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Formato común de los catálogos simples de tintas: referencias, motivos de rechazo y motivos de desecho
    public class TintaCatalogoDto
    {
        public int id { get; set; }

        public string nombre { get; set; } = null!;

        public bool activo { get; set; }
    }
}
