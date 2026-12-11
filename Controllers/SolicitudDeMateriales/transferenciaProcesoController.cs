using System.Globalization;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.DotNet.Scaffolding.Shared.Messaging;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Etiquetas.EtiquetaOf;
using Sistema_Produccion_3_Backend.DTO.Pesaje;
using Sistema_Produccion_3_Backend.DTO.SolicitudDeMateriales.TransferenciaProceso;
using Sistema_Produccion_3_Backend.DTO.SolicitudDeMateriales.TransferenciaProceso.Batch;
using Sistema_Produccion_3_Backend.Models;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace Sistema_Produccion_3_Backend.Controllers.SolicitudDeMateriales
{
    [Route("api/[controller]")]
    [ApiController]
    public class transferenciaProcesoController : ControllerBase
    {
        // El estado se guarda como texto; el frontend manda el id y aquí se traduce
        private static readonly Dictionary<int, string> EstadosTransferencia = new()
        {
            { 1, "Pendiente" },
            { 2, "Entregado" },
            { 3, "Confirmada" }
        };

        private readonly base_nuevaContext _context;
        private readonly IMapper _mapper;

        public transferenciaProcesoController(base_nuevaContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // GET: api/<transferenciaProcesoController>
        [HttpGet("get")]
        public async Task<ActionResult<IEnumerable<transferenciaProcesoDto>>> GettransferenciaaOf()
        {
            var transferenciaProceso = await _context.transferenciaProceso
                .Include(t => t.idOrigenNavigation)
                    .ThenInclude(p => p.idTableroNavigation)
                .Include(t => t.recibidoPorNavigation)
                .Include(t => t.enviadoPorNavigation)
                .OrderByDescending(t => t.idTransferencia)
                .ToListAsync();
            var transferenciaProcesoDto = _mapper.Map<List<transferenciaProcesoDto>>(transferenciaProceso);

            return (transferenciaProcesoDto);
        }

        // GET api/<transferenciaProcesoController>/5
        [HttpGet("get/{id}")]
        public async Task<ActionResult<TransferenciaPesajeDto>> GettransferenciaaOf(int id)
        {
            var transferenciaProcesoDto = await ProyectarTransferenciaPesaje(_context.transferenciaProceso
                    .Where(t => t.idTransferencia == id))
                .FirstOrDefaultAsync();

            if (transferenciaProcesoDto == null)
            {
                return NotFound($"No se encontro la etiqueta con id {id}");
            }

            var transferencias = new List<TransferenciaPesajeDto> { transferenciaProcesoDto };
            await AgregarMaterial(transferencias);

            var tarimas = await ObtenerTarimasPorTransferencia(transferencias.Select(t => (t.idTransferencia, t.idLote)).ToList());
            transferenciaProcesoDto.tarimas = _mapper.Map<List<PesajeTarimaDto>>(tarimas[id]);
            transferenciaProcesoDto.tarimasPesadas = transferenciaProcesoDto.tarimas.Count;

            return Ok(transferenciaProcesoDto);
        }

        // GET api/transferenciaProceso/get/transferenciasProcesos/pendientes
        [HttpGet("get/transferenciasProcesos/pendientes")]
        public async Task<ActionResult<IEnumerable<TransferenciaPesajeDto>>> GetTransferenciasPendientes()
        {
            var transferencias = await ProyectarTransferenciaPesaje(_context.transferenciaProceso
                    .Where(t => t.estado == "Pendiente"))
                .OrderByDescending(t => t.idTransferencia)
                .ToListAsync();

            await AgregarMaterial(transferencias);

            // El listado solo lleva el conteo; el detalle de tarimas queda en get/{id}
            var tarimas = await ObtenerTarimasPorTransferencia(transferencias.Select(t => (t.idTransferencia, t.idLote)).ToList());
            foreach (var transferencia in transferencias)
            {
                transferencia.tarimasPesadas = tarimas[transferencia.idTransferencia].Count;
            }

            return Ok(transferencias);
        }

        // Omite los campos que se llenan al confirmar la recepción (fechaRecepcion, recibidoPor, cantidadConfirmada)
        private IQueryable<TransferenciaPesajeDto> ProyectarTransferenciaPesaje(IQueryable<transferenciaProceso> transferencias)
        {
            return transferencias
                .AsNoTracking()
                .Select(t => new TransferenciaPesajeDto
                {
                    idTransferencia = t.idTransferencia,
                    idLote = t.idLote,
                    codLote = t.idLoteNavigation.codLote,
                    unidadDeMedida = t.unidadDeMedida,
                    // unidadDeMedida se guarda como texto ("Pliegos"); se acepta también el idUnidad
                    nombreUnidadDeMedida = _context.unidadesMedida
                        .Where(u => u.nombre == t.unidadDeMedida || u.idUnidad.ToString() == t.unidadDeMedida)
                        .Select(u => u.nombre)
                        .FirstOrDefault() ?? t.unidadDeMedida,
                    tipo = t.tipo,
                    estado = t.estado,
                    idOrigen = t.idOrigen,
                    nombreTablero = t.idOrigenNavigation.idTableroNavigation.nombreTablero,
                    fechaEnvio = t.fechaEnvio,
                    enviadoPor = t.enviadoPor,
                    nombreEnviadoPor = t.enviadoPorNavigation.nombres + " " + t.enviadoPorNavigation.apellidos,
                    cantidadEnviada = t.cantidadEnviada,
                    idDestino = t.idDestino,
                    nombreTableroDestino = t.idDestinoNavigation.idTableroNavigation.nombreTablero,
                    idMaquina = t.idDestinoNavigation.idTableroNavigation.idMaquina,
                    maquina = t.idDestinoNavigation.idTableroNavigation.idMaquinaNavigation.nombreMaquina,
                    observaciones = t.observaciones,
                    idProduccion = t.idProduccion,
                    areaOrigen = t.areaOrigen,
                    nombreAreaOrigen = t.areaOrigenNavigation.nombreArea,
                    areaDestino = t.areaDestino,
                    nombreAreaDestino = t.areaDestinoNavigation.nombreArea,
                    oFDestino = t.oFDestino,
                    cliente = t.oFDestinoNavigation.clienteOf,
                    producto = t.oFDestinoNavigation.productoOf,
                    idSolicitudOrigen = t.idSolicitudOrigen,
                    idMaterialSAP = t.idMaterialSAP,
                    materialDescripcion = t.materialDescripcion,
                    tipoComponente = t.tipoComponente,
                    nombreTipoComponente = t.tipoComponenteNavigation.descripcion,
                    idPreliminar = t.idPreliminar,
                    idMotivoFinalizacion = t.idMotivoFinalizacion,
                    nombreMotivoFinalizacion = t.idMotivoFinalizacionNavigation.nombre,
                    comentarioFinalizacion = t.comentarioFinalizacion,
                    lote = t.idLote == null ? null : new LoteTransferenciaDto
                    {
                        largo = t.idLoteNavigation.largo,
                        ancho = t.idLoteNavigation.ancho,
                        cantidadPliegos = t.idLoteNavigation.cantidadPliegos
                    }
                });
        }

        // idMaterialSAP no tiene relación en el modelo y material.idMaterial usa otra intercalación
        // (SQL_Latin1_General_CP1_CI_AS), por eso se consulta aparte forzando la de la base
        private async Task AgregarMaterial(List<TransferenciaPesajeDto> transferencias)
        {
            var idsMaterial = transferencias
                .Where(t => !string.IsNullOrWhiteSpace(t.idMaterialSAP))
                .Select(t => t.idMaterialSAP!)
                .Distinct()
                .ToList();

            if (idsMaterial.Count == 0)
            {
                return;
            }

            var materiales = await _context.material
                .AsNoTracking()
                .Where(m => idsMaterial.Contains(EF.Functions.Collate(m.idMaterial, "Modern_Spanish_CI_AS")))
                .Select(m => new { m.idMaterial, m.nombreMaterial, m.tipoMaterial, m.marca, m.calibre, m.gramaje })
                .ToListAsync();

            var materialPorId = materiales
                .GroupBy(m => m.idMaterial, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var transferencia in transferencias)
            {
                if (transferencia.idMaterialSAP == null || !materialPorId.TryGetValue(transferencia.idMaterialSAP, out var material))
                {
                    continue;
                }

                transferencia.material = new MaterialTransferenciaDto
                {
                    nombreMaterial = material.nombreMaterial,
                    tipo = material.tipoMaterial,
                    marca = material.marca,
                    calibre = material.calibre,
                    gramaje = decimal.TryParse(material.gramaje, NumberStyles.Number, CultureInfo.InvariantCulture, out var gramaje)
                        ? gramaje
                        : null
                };
            }
        }

        [HttpGet("get/transferenciasProcesos/pendientesOf/{of}")]
        public async Task<ActionResult<IEnumerable<transferenciaProcesoDto>>> GetTransferenciasPendientesOf(int of)
        {
            // Filtrar en base de datos usando navegación
            var transferenciasProcesos = await _context.transferenciaProceso
                .Include(t => t.idOrigenNavigation) // trae también el procesoOf
                .Include(t => t.idOrigenNavigation)
                    .ThenInclude(p => p.idTableroNavigation)
                .Include(t => t.recibidoPorNavigation)
                .Include(t => t.enviadoPorNavigation)
                .Where(t => t.estado == "Pendiente" // o el valor de estado pendiente en tu BD
                    && t.idOrigenNavigation.oF == of) // aquí filtras por OF
                .ToListAsync();

            var transferenciasProcesosDto = _mapper.Map<List<transferenciaProcesoDto>>(transferenciasProcesos);
            await AgregarTarimasPesadas(transferenciasProcesosDto);

            if (transferenciasProcesosDto == null || !transferenciasProcesosDto.Any())
            {
                return NotFound($"No se encontraron transferencias pendientes para la orden de fabricación {of}");
            }

            return Ok(transferenciasProcesosDto);
        }

        [HttpGet("get/transferenciasProcesos/pendientes/area/{idArea}/of/{oF}")]
        public async Task<ActionResult<IEnumerable<transferenciaProcesoDto>>> GetTransferenciasPendientesOfArea(int idArea, int oF)
        {
            // Filtrar en base de datos usando navegación
            var transferenciasProcesos = await _context.transferenciaProceso
                .Include(t => t.idOrigenNavigation) // trae también el procesoOf
                .Include(t => t.areaDestinoNavigation)
                .Include(t => t.idOrigenNavigation)
                    .ThenInclude(p => p.idTableroNavigation)
                .Include(t => t.recibidoPorNavigation)
                .Include(t => t.enviadoPorNavigation)
                .Where(t => t.estado == "Pendiente" // o el valor de estado pendiente en tu BD
                    && t.areaDestinoNavigation.idArea == idArea && t.idOrigenNavigation.oF == oF) // aquí filtras por OF
                .ToListAsync();

            var transferenciasProcesosDto = _mapper.Map<List<transferenciaProcesoDto>>(transferenciasProcesos);
            await AgregarTarimasPesadas(transferenciasProcesosDto);

            if (transferenciasProcesosDto == null || !transferenciasProcesosDto.Any())
            {
                return NotFound($"No se encontraron transferencias pendientes");
            }

            return Ok(transferenciasProcesosDto);
        }

        [HttpGet("get/transferenciasProcesos/pendientesOf/procesoDestino/{id_destino}")]
        public async Task<ActionResult<IEnumerable<transferenciaProcesoDto>>> GetTransferenciasPendientesOfProcesoDestino(int id_destino)
        {
            // Filtrar en base de datos usando navegación
            var transferenciasProcesos = await _context.transferenciaProceso
                .Include(t => t.idOrigenNavigation) // trae también el procesoOf
                .Include(t => t.idOrigenNavigation)
                    .ThenInclude(p => p.idTableroNavigation)
                .Include(t => t.recibidoPorNavigation)
                .Include(t => t.enviadoPorNavigation)
                .Where(t => t.estado == "Pendiente" // o el valor de estado pendiente en tu BD
                    && t.idDestino == id_destino) // aquí filtras por OF
                .ToListAsync();

            var transferenciasProcesosDto = _mapper.Map<List<transferenciaProcesoDto>>(transferenciasProcesos);
            await AgregarTarimasPesadas(transferenciasProcesosDto);

            if (transferenciasProcesosDto == null || !transferenciasProcesosDto.Any())
            {
                return NotFound($"No se encontraron transferencias pendientes para la orden de fabricación");
            }

            return Ok(transferenciasProcesosDto);
        }

        // Agrega a cada transferencia sus tarimas no canceladas: las ya ligadas a la transferencia
        // y las pesadas del mismo lote que todavía no se han transferido
        private async Task AgregarTarimasPesadas(List<transferenciaProcesoDto> transferencias)
        {
            var tarimas = await ObtenerTarimasPorTransferencia(transferencias.Select(t => (t.idTransferencia, t.idLote)).ToList());

            foreach (var transferencia in transferencias)
            {
                transferencia.tarimas = _mapper.Map<List<PesajeTarimaDto>>(tarimas[transferencia.idTransferencia]);
                transferencia.tarimasPesadas = transferencia.tarimas.Count;
            }
        }

        private async Task<Dictionary<int, List<pesajeTarima>>> ObtenerTarimasPorTransferencia(List<(int idTransferencia, int? idLote)> transferencias)
        {
            if (transferencias.Count == 0)
            {
                return new Dictionary<int, List<pesajeTarima>>();
            }

            var idsTransferencia = transferencias.Select(t => t.idTransferencia).ToList();
            var idsLote = transferencias.Where(t => t.idLote.HasValue).Select(t => t.idLote!.Value).Distinct().ToList();

            var tarimas = await _context.pesajeTarima
                .AsNoTracking()
                .Where(p => !p.cancelado
                    && ((p.idTransferencia != null && idsTransferencia.Contains(p.idTransferencia.Value))
                        || (p.idTransferencia == null && idsLote.Contains(p.idLote))))
                .OrderBy(p => p.correlativo)
                .ToListAsync();

            return transferencias.ToDictionary(
                t => t.idTransferencia,
                t => tarimas
                    .Where(p => p.idTransferencia == t.idTransferencia
                        || (p.idTransferencia == null && p.idLote == t.idLote))
                    .ToList());
        }

        [HttpGet("get/transferenciasProcesos/enviadas/{id_origen}")]
        public async Task<ActionResult<IEnumerable<transferenciaProcesoDto>>> GetTransferenciasPendientesOfIdOrigen(int id_origen)
        {
            // Filtrar en base de datos usando navegación
            var transferenciasProcesos = await _context.transferenciaProceso
                .Include(t => t.idOrigenNavigation) // trae también el procesoOf
                .Include(t => t.idOrigenNavigation)
                    .ThenInclude(p => p.idTableroNavigation)
                .Include(t => t.recibidoPorNavigation)
                .Include(t => t.enviadoPorNavigation)
                .Where(t => t.idOrigen == id_origen) // aquí filtras por OF
                .ToListAsync();

            var transferenciasProcesosDto = _mapper.Map<List<transferenciaProcesoDto>>(transferenciasProcesos);

            if (transferenciasProcesosDto == null || !transferenciasProcesosDto.Any())
            {
                return NotFound($"No se encontraron transferencias pendientes para la orden de fabricación");
            }

            return Ok(transferenciasProcesosDto);
        }

        [HttpGet("get/transferenciasProcesos/pendientesOfLote/{of}")]
        public async Task<ActionResult<IEnumerable<transferenciaProcesoDto>>> GetTransferenciasPendientesOfLote(int of)
        {
            // Incluimos la cadena completa de navegación para evitar Lazy Loading
            var transferenciasProcesos = await _context.transferenciaProceso
                .Include(t => t.idOrigenNavigation)
                    .ThenInclude(p => p.idTableroNavigation)
                .Include(t => t.recibidoPorNavigation)
                .Include(t => t.enviadoPorNavigation)
                .Where(o => o.oFDestino == of)
                .ToListAsync();

            var transferenciasProcesosDto = _mapper.Map<List<transferenciaProcesoDto>>(transferenciasProcesos);

            if (transferenciasProcesosDto == null || !transferenciasProcesosDto.Any())
            {
                return NotFound($"No se encontraron transferencias pendientes para la orden de fabricación {of}");
            }

            return Ok(transferenciasProcesosDto);
        }


        [HttpGet("get/transferenciasProcesos/confirmadas/{idDestino}")]
        public async Task<ActionResult<IEnumerable<transferenciaProcesoDto>>> GetTransferenciasConfirmadasDestino(int idDestino)
        {
            // Filtrar en base de datos usando navegación
            var transferenciasProcesos = await _context.transferenciaProceso
                .Include(t => t.idOrigenNavigation) // trae también el procesoOf
                .Include(t => t.idOrigenNavigation)
                    .ThenInclude(p => p.idTableroNavigation)
                .Include(t => t.recibidoPorNavigation)
                .Include(t => t.enviadoPorNavigation)
                .Where(t => t.estado == "Confirmada" // o el valor de estado pendiente en tu BD
                    && t.idDestino == idDestino) // aquí filtras por OF
                .ToListAsync();

            var transferenciasProcesosDto = _mapper.Map<List<transferenciaProcesoDto>>(transferenciasProcesos);

            if (transferenciasProcesosDto == null || !transferenciasProcesosDto.Any())
            {
                return NotFound($"No se encontraron transferencias pendientes para el proceso con id: {idDestino}");
            }

            return Ok(transferenciasProcesosDto);
        }

        // GET api/transferenciaProceso/get/transferenciasProcesos/estado/1
        [HttpGet("get/transferenciasProcesos/estado/{idEstado}")]
        public async Task<ActionResult<IEnumerable<transferenciaProcesoDto>>> GetTransferenciasPorEstado(int idEstado)
        {
            if (!EstadosTransferencia.TryGetValue(idEstado, out var estado))
            {
                return BadRequest(new { mensaje = "idEstado debe ser 1 (Pendiente), 2 (Entregado) o 3 (Confirmada)" });
            }

            var transferenciasProcesos = await _context.transferenciaProceso
                .AsNoTracking()
                .Include(t => t.idOrigenNavigation)
                    .ThenInclude(p => p.idTableroNavigation)
                .Include(t => t.recibidoPorNavigation)
                .Include(t => t.enviadoPorNavigation)
                .Where(t => t.estado == estado)
                .OrderByDescending(t => t.idTransferencia)
                .ToListAsync();

            return Ok(_mapper.Map<List<transferenciaProcesoDto>>(transferenciasProcesos));
        }

        [HttpGet("get/idSolicitudOrigen/{idSolicitudOrigen}")]
        public async Task<ActionResult<IEnumerable<transferenciaProcesoDto>>> GetetiquetaOfIdSolicitudOrigen(int idSolicitudOrigen)
        {
            var transferenciaProceso = await _context.transferenciaProceso
                .Include(t => t.idOrigenNavigation)
                  .ThenInclude(p => p.idTableroNavigation)
                .Include(t => t.recibidoPorNavigation)
                .Include(t => t.enviadoPorNavigation)
                .Where(t => t.idSolicitudOrigen == idSolicitudOrigen)
                .ToListAsync();

            var transferenciaProcesoDto = _mapper.Map<List<transferenciaProcesoDto>>(transferenciaProceso);

            return (transferenciaProcesoDto);
        }

        // POST api/<transferenciaProcesoController>
        [HttpPost("post")]
        public async Task<ActionResult<transferenciaProceso>> PostetiquetaOf(AddTransferenciaProcesoDto addTransferenciaProcesoDto)
        {
            var transferenciaProceso = _mapper.Map<transferenciaProceso>(addTransferenciaProcesoDto);
            _context.transferenciaProceso.Add(transferenciaProceso);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GettransferenciaaOf", new { id = transferenciaProceso.idTransferencia }, transferenciaProceso);
        }

        [HttpPost("post/batch")]
        public async Task<IActionResult> BatchAddTransferencia([FromBody] BatchAddTransferenciaProcesoDto batchAddDto)
        {
            if (batchAddDto.transferenciasProcesos == null || !batchAddDto.transferenciasProcesos.Any())
            {
                return BadRequest("La lista de transferencias de procesos está vacía.");
            }

            var transferenciaProcesos = batchAddDto.transferenciasProcesos.Select(dto => _mapper.Map<transferenciaProceso>(dto)).ToList();

            await _context.transferenciaProceso.AddRangeAsync(transferenciaProcesos);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al guardar las transferencias de procesos: {ex.Message}");
            }

            return Ok(new
            {
                Message = "Transferencias de procesos agregadas exitosamente.",
                TransferenciasAgregadas = transferenciaProcesos
            });
        }

        // PUT api/<transferenciaProcesoController>/5
        [HttpPut("put/{id}")]
        public async Task<IActionResult> PutetiquetaOf(int id, UpdateTransferenciaProcesoDto updateTransferenciaProcesoDto)
        {
            var transferenciaProceso = await _context.transferenciaProceso.FindAsync(id);
            if (transferenciaProceso == null)
            {
                return NotFound($"No se encontro la etiqueta con el id {id}");
            }

            _mapper.Map(updateTransferenciaProcesoDto, transferenciaProceso);
            _context.Entry(transferenciaProceso).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!transferenciaProcesoExist(id))
                {
                    return BadRequest();
                }
                else
                {
                    throw;
                }
            }

            return Ok(updateTransferenciaProcesoDto);
        }

        private bool transferenciaProcesoExist(int id)
        {
            return _context.transferenciaProceso.Any(e => e.idTransferencia == id);
        }

    }
}
