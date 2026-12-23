using Microsoft.Extensions.Options;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Services.Anexos
{
    public class AnexoService : IAnexoService
    {
        /// <summary>
        /// Tipos de entidad que puede usar el código nuevo. TipoEntidad es parte de la ruta en el NAS,
        /// por eso no se acepta ningún otro valor.
        /// </summary>
        public static readonly IReadOnlySet<string> TiposPermitidos = new HashSet<string>(StringComparer.Ordinal)
        {
            TipoEntidadAnexo.GiraRuta,
            TipoEntidadAnexo.GiraGestion,
            TipoEntidadAnexo.GastoGira,
            TipoEntidadAnexo.IncidenciaGira,
            TipoEntidadAnexo.GestionLogistica,
        };

        private readonly base_nuevaContext _context;
        private readonly AnexoOptions _opciones;
        private readonly ILogger<AnexoService> _logger;
        private readonly List<string> _escritos = new();

        public AnexoService(base_nuevaContext context, IOptions<AnexoOptions> opciones, ILogger<AnexoService> logger)
        {
            _context = context;
            _opciones = opciones.Value;
            _logger = logger;
        }

        public void Validar(string tipoEntidad, IFormFile archivo)
        {
            if (!TiposPermitidos.Contains(tipoEntidad))
                throw new AnexoInvalidoException("Tipo de anexo no permitido.");
            if (archivo is null || archivo.Length == 0)
                throw new AnexoInvalidoException("El archivo está vacío.");
            if (archivo.Length > _opciones.TamanoMaximoMb * 1024L * 1024L)
                throw new AnexoInvalidoException($"El archivo pasa de {_opciones.TamanoMaximoMb} MB.");

            var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (!_opciones.Extensiones.Contains(extension, StringComparer.OrdinalIgnoreCase))
                throw new AnexoInvalidoException($"Solo se aceptan archivos {string.Join(", ", _opciones.Extensiones)}.");
        }

        public async Task<anexos_NEXO> GuardarAsync(string tipoEntidad, int entidadId, IFormFile archivo, string subidoPor,
            string? descripcion, CancellationToken ct = default)
        {
            Validar(tipoEntidad, archivo);
            if (string.IsNullOrWhiteSpace(_opciones.RutaBase))
                throw new InvalidOperationException("Falta configurar Anexos:RutaBase.");

            var carpeta = Path.Combine(_opciones.RutaBase, tipoEntidad, entidadId.ToString());
            Directory.CreateDirectory(carpeta);

            // Nombre único: el original se guarda en NombreArchivo para mostrarlo.
            var nombreOriginal = Sanear(Path.GetFileName(archivo.FileName));
            var extension = Path.GetExtension(nombreOriginal).ToLowerInvariant();
            var ruta = Path.Combine(carpeta, $"{Guid.NewGuid():N}{extension}");

            await using (var destino = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write))
            {
                await archivo.CopyToAsync(destino, ct);
            }
            _escritos.Add(ruta);

            var anexo = new anexos_NEXO
            {
                TipoEntidad = tipoEntidad,
                EntidadId = entidadId,
                NombreArchivo = nombreOriginal,
                RutaArchivo = ruta,
                FechaSubida = DateTime.Now,
                SubidoPor = subidoPor,
                Descripcion = descripcion
            };
            _context.anexos_NEXO.Add(anexo);
            return anexo;
        }

        public void DescartarArchivos()
        {
            foreach (var ruta in _escritos)
            {
                try
                {
                    if (File.Exists(ruta)) File.Delete(ruta);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "No se pudo borrar el anexo huérfano {Archivo}", Path.GetFileName(ruta));
                }
            }
            _escritos.Clear();
        }

        private static string Sanear(string nombre)
        {
            var invalidos = Path.GetInvalidFileNameChars();
            var limpio = new string(nombre.Select(c => invalidos.Contains(c) ? '_' : c).ToArray()).Trim();
            if (string.IsNullOrEmpty(limpio)) limpio = "archivo";
            return limpio.Length > 200 ? limpio[^200..] : limpio;
        }
    }

    /// <summary>Valores de anexos_NEXO.TipoEntidad del módulo Logística (camelCase, como casoCalidad).</summary>
    public static class TipoEntidadAnexo
    {
        public const string GiraRuta = "giraRuta";
        public const string GiraGestion = "giraGestion";
        public const string GastoGira = "gastoGira";
        public const string IncidenciaGira = "incidenciaGira";
        public const string GestionLogistica = "gestionLogistica";
    }
}
