using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    [Route("api/[controller]")]
    [ApiController]
    public class bitacoraRequerimientoTintaController : ControllerBase
    {
        private readonly base_nuevaContext _context;

        public bitacoraRequerimientoTintaController(base_nuevaContext context)
        {
            _context = context;
        }

        // GET api/bitacoraRequerimientoTinta/get/requerimiento/104
        [HttpGet("get/requerimiento/{id:int}")]
        public async Task<ActionResult<IEnumerable<BitacoraRequerimientoTintaDto>>> GetBitacoraRequerimiento(int id)
        {
            if (!await _context.tintaRequerimiento.AnyAsync(r => r.idRequerimiento == id))
            {
                return NotFound(new { mensaje = $"No se encontró el requerimiento con el id {id}" });
            }

            // De la más reciente a la más antigua; idEvento desempata eventos guardados en la misma acción
            var eventos = await _context.bitacoraRequerimientoTinta
                .AsNoTracking()
                .Where(b => b.idRequerimiento == id)
                .OrderByDescending(b => b.fecha)
                .ThenByDescending(b => b.idEvento)
                .Select(b => new BitacoraRequerimientoTintaDto
                {
                    idEvento = b.idEvento,
                    idTipoEvento = b.idTipoEvento,
                    nombreTipoEvento = b.idTipoEventoNavigation.nombre,
                    comentario = b.comentario,
                    estadoAnterior = b.estadoAnterior,
                    nombreEstadoAnterior = b.estadoAnteriorNavigation.nombreEstado,
                    estadoNuevo = b.estadoNuevo,
                    nombreEstadoNuevo = b.estadoNuevoNavigation.nombreEstado,
                    idIntento = b.idIntento,
                    numeroIntento = b.idIntento == null ? null : b.idIntentoNavigation.numero,
                    idLote = b.idLote,
                    codigoLote = b.idLoteNavigation.codigo,
                    usuario = b.usuario,
                    nombreUsuario = b.usuario == null ? null : b.usuarioNavigation.nombres + " " + b.usuarioNavigation.apellidos,
                    fecha = b.fecha
                })
                .ToListAsync();

            return Ok(eventos);
        }
    }
}
