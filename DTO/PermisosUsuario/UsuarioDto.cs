using Sistema_Produccion_3_Backend.Services;
using System.Text.Json.Serialization;
using Sistema_Produccion_3_Backend.DTO.PermisosUsuario.Rol;
using Sistema_Produccion_3_Backend.DTO.PermisosUsuario.PermisoMaquina;

namespace Sistema_Produccion_3_Backend.DTO.PermisosUsuario
{
    public class UsuarioDto
    {
        public string? user { get; set; }

        public int? idRol { get; set; }

        public int? idCargo { get; set; }

        public int? idArea { get; set; }

        public bool? status { get; set; }

        public string? nombres { get; set; }

        public string? apellidos { get; set; }

        public string? email { get; set; }

        [JsonConverter(typeof(JsonDateConverter))]
        public DateTime? fechaDeCreacion { get; set; }

        [JsonConverter(typeof(JsonDateConverter))]
        public DateTime? ultimaActualizacion { get; set; }

        public string? actualizadoPor { get; set; }

        public int? codEmpleado { get; set; }

        public RolDto? rol { get; set; }

        public string? cargo { get; set; }

        // Nombres resueltos. "cargo" se mantiene por compatibilidad; nombreCargo trae el mismo valor.
        public string? nombreRol { get; set; }

        public string? nombreCargo { get; set; }

        public string? nombreArea { get; set; }

        /// <summary>Solo lo llenan usuario/get y usuario/get/{user}; en otros endpoints sale null.</summary>
        public string? nombreActualizadoPor { get; set; }

        public List<PermisoMaquinaDto>? permisosMaquina { get; set; }

    }
}
