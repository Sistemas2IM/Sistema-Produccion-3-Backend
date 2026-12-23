using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Services.Anexos
{
    /// <summary>
    /// Guarda archivos en el NAS y su fila en anexos_NEXO dentro de la operación que los usa.
    /// Uso: GuardarAsync dentro de la transacción del servicio (no llama a SaveChanges);
    /// si la transacción falla, llamar a DescartarArchivos() para borrar del NAS lo que ya se escribió.
    /// </summary>
    public interface IAnexoService
    {
        /// <summary>Valida el archivo sin escribirlo. Lanza AnexoInvalidoException.</summary>
        void Validar(string tipoEntidad, IFormFile archivo);

        Task<anexos_NEXO> GuardarAsync(string tipoEntidad, int entidadId, IFormFile archivo, string subidoPor,
            string? descripcion, CancellationToken ct = default);

        void DescartarArchivos();
    }

    public class AnexoInvalidoException : Exception
    {
        public AnexoInvalidoException(string message) : base(message) { }
    }
}
