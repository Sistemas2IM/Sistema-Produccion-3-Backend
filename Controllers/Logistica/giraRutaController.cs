using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Filters;
using Sistema_Produccion_3_Backend.Services.Comun;
using Sistema_Produccion_3_Backend.Services.Logistica;
using Sistema_Produccion_3_Backend.Services.Permisos;

namespace Sistema_Produccion_3_Backend.Controllers.Logistica
{
    [Route("api/[controller]")]
    public class giraRutaController : LogisticaControllerBase
    {
        private readonly IGiraRutaService _servicio;
        private readonly IGiraMotoristaService _motorista;
        private readonly IAccionesMotoristaService _acciones;
        private readonly IUsuarioActual _usuario;

        public giraRutaController(IGiraRutaService servicio, IGiraMotoristaService motorista,
            IAccionesMotoristaService acciones, IUsuarioActual usuario)
        {
            _servicio = servicio;
            _motorista = motorista;
            _acciones = acciones;
            _usuario = usuario;
        }

        /// <summary>Lista con filtros (desde, hasta, idEstado, motorista).</summary>
        [HttpGet("get")]
        [RequierePermiso(SubModuloLogistica.GirasRuta)]
        public async Task<ActionResult<List<GiraRutaListaDto>>> Get([FromQuery] FiltroGirasDto filtro, CancellationToken ct) =>
            Ok(await _servicio.ListarAsync(filtro, ct));

        /// <summary>Detalle con paradas, revisión, gastos y liquidación. La bitácora solo viene con ver_logs.</summary>
        [HttpGet("get/{id:int}")]
        [RequierePermiso(SubModuloLogistica.GirasRuta)]
        public async Task<ActionResult<GiraRutaDto>> GetById(int id, CancellationToken ct)
        {
            var gira = await _servicio.ObtenerAsync(id, _usuario.Requerido(), ct);
            return gira is null ? NotFound(new { message = "La gira no existe." }) : Ok(gira);
        }

        /// <summary>
        /// Agregar en Giras de ruta, o Agregar y planificar en Traslados si todas las gestiones son traslados.
        /// El permiso se revisa en el servicio porque depende de las gestiones.
        /// </summary>
        [HttpPost("post")]
        public async Task<ActionResult<GiraCreateResponseDTO>> Post(AddGiraRutaDto dto, CancellationToken ct)
        {
            var id = await _servicio.CrearAsync(dto, _usuario.Requerido(), ct);
            return CreatedAtAction(nameof(GetById), new { id },
                new GiraCreateResponseDTO { idGira = id, codigo = id.ToString(), message = "Gira creada en Borrador." });
        }

        [HttpPut("put/{id:int}")]
        [RequierePermiso(SubModuloLogistica.GirasRuta, AccionPermiso.Editar)]
        public async Task<IActionResult> Put(int id, UpdateGiraRutaDto dto, CancellationToken ct)
        {
            await _servicio.ActualizarAsync(id, dto, _usuario.Requerido(), ct);
            return NoContent();
        }

        /// <summary>Lista completa de gestiones en el orden de visita; las que no vengan vuelven a Pendiente.</summary>
        [HttpPut("put/{id:int}/paradas")]
        [RequierePermiso(SubModuloLogistica.GirasRuta, AccionPermiso.Editar)]
        public async Task<IActionResult> PutParadas(int id, ParadasGiraInputDto dto, CancellationToken ct)
        {
            await _servicio.ActualizarParadasAsync(id, dto.idsGestion!, _usuario.Requerido(), ct);
            return NoContent();
        }

        /// <summary>Borrador → Asignada. Con bloqueos responde 422 { message, bloqueos }.</summary>
        [HttpPut("put/{id:int}/confirmar")]
        [RequierePermiso(SubModuloLogistica.GirasRuta, PermisoLogistica.ConfirmarGira)]
        public async Task<ActionResult<ConfirmarGiraResponseDTO>> PutConfirmar(int id, CancellationToken ct) =>
            Ok(new ConfirmarGiraResponseDTO
            {
                message = "Gira confirmada.",
                avisos = await _servicio.ConfirmarAsync(id, _usuario.Requerido(), ct)
            });

        [HttpPut("put/{id:int}/cancelar")]
        [RequierePermiso(SubModuloLogistica.GirasRuta, PermisoLogistica.CancelarGira)]
        public async Task<IActionResult> PutCancelar(int id, CancelarGiraDto dto, CancellationToken ct)
        {
            await _servicio.CancelarAsync(id, dto, _usuario.Requerido(), ct);
            return NoContent();
        }

        // ---------------------------------------------------------------- App del motorista

        /// <summary>Gira en ruta o la siguiente por salir. 204 si no tiene.</summary>
        [HttpGet("get/motorista/{user}/actual")]
        [RequierePermiso(SubModuloLogistica.RutaMotorista)]
        public async Task<ActionResult<GiraMotoristaDto>> GetActual(string user, CancellationToken ct)
        {
            var gira = await _motorista.ObtenerActualAsync(Propio(user), ct);
            return gira is null ? NoContent() : Ok(gira);
        }

        [HttpGet("get/motorista/{user}/proximas")]
        [RequierePermiso(SubModuloLogistica.RutaMotorista)]
        public async Task<ActionResult<List<GiraMotoristaListaDto>>> GetProximas(string user, CancellationToken ct) =>
            Ok(await _motorista.ListarProximasAsync(Propio(user), ct));

        [HttpGet("get/motorista/{user}/anteriores")]
        [RequierePermiso(SubModuloLogistica.RutaMotorista)]
        public async Task<ActionResult<List<GiraMotoristaListaDto>>> GetAnteriores(string user, CancellationToken ct) =>
            Ok(await _motorista.ListarAnterioresAsync(Propio(user), ct));

        [HttpPut("put/{id:int}/carga")]
        [RequierePermiso(SubModuloLogistica.RutaMotorista, PermisoLogistica.RegistrarResultado)]
        public async Task<ActionResult<GiraMotoristaDto>> PutCarga(int id, ConfirmarCargaDto dto, CancellationToken ct) =>
            Ok(await _acciones.ConfirmarCargaAsync(id, dto, _usuario.Requerido(), ct));

        /// <summary>multipart/form-data: "datos" (JSON de ArranqueDto) y "foto" del tablero.</summary>
        [HttpPut("put/{id:int}/arranque")]
        [Consumes("multipart/form-data")]
        [RequierePermiso(SubModuloLogistica.RutaMotorista, PermisoLogistica.RegistrarResultado)]
        public async Task<ActionResult<GiraMotoristaDto>> PutArranque(int id, [FromForm] string? datos, IFormFile? foto, CancellationToken ct)
        {
            if (foto is null) ModelState.AddModelError("foto", "Falta la foto del tablero.");
            var dto = await LeerDatosAsync<ArranqueDto>(datos, ct);
            return dto is null
                ? DatosInvalidos()
                : Ok(await _acciones.RegistrarArranqueAsync(id, dto, foto!, _usuario.Requerido(), ct));
        }

        [HttpPut("put/{id:int}/pasarPendientes")]
        [RequierePermiso(SubModuloLogistica.RutaMotorista, PermisoLogistica.PasarSiguienteGira)]
        public async Task<ActionResult<GiraMotoristaDto>> PutPasarPendientes(int id, PasarPendientesDto dto, CancellationToken ct) =>
            Ok(await _acciones.PasarPendientesAsync(id, dto.pasarPendientes!.Value, _usuario.Requerido(), ct));

        /// <summary>multipart/form-data: "datos" (JSON de CierreGiraDto) y "foto" del tablero.</summary>
        [HttpPut("put/{id:int}/cierre")]
        [Consumes("multipart/form-data")]
        [RequierePermiso(SubModuloLogistica.RutaMotorista, PermisoLogistica.RegistrarResultado)]
        public async Task<ActionResult<GiraMotoristaDto>> PutCierre(int id, [FromForm] string? datos, IFormFile? foto, CancellationToken ct)
        {
            if (foto is null) ModelState.AddModelError("foto", "Falta la foto del tablero.");
            var dto = await LeerDatosAsync<CierreGiraDto>(datos, ct);
            return dto is null
                ? DatosInvalidos()
                : Ok(await _acciones.CerrarAsync(id, dto, foto!, _usuario.Requerido(), ct));
        }

        /// <summary>El motorista solo consulta sus giras: el usuario de la ruta debe ser el del token.</summary>
        private string Propio(string user)
        {
            var actual = _usuario.Requerido();
            return string.Equals(user, actual, StringComparison.OrdinalIgnoreCase)
                ? actual
                : throw new LogisticaProhibidoException("Solo puedes consultar tus propias giras.");
        }
    }
}
