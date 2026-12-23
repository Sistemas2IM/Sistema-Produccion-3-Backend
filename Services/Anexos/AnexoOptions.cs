namespace Sistema_Produccion_3_Backend.Services.Anexos
{
    /// <summary>Sección "Anexos" de la configuración. RutaBase va en user-secrets o en variables de entorno.</summary>
    public class AnexoOptions
    {
        public const string Seccion = "Anexos";

        public string RutaBase { get; set; } = "";
        public int TamanoMaximoMb { get; set; } = 10;
        public string[] Extensiones { get; set; } = [".jpg", ".jpeg", ".png", ".webp", ".pdf"];
    }
}
