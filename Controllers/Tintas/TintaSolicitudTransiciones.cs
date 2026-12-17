using Microsoft.AspNetCore.Mvc;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    // Transiciones de los requerimientos ligados a una solicitud a bodega (T36, T37 y T39)
    public static class TintaSolicitudTransiciones
    {
        // Valida las transiciones de requerimientos ligadas a una solicitud: sin repetir, con estado esperado y eventos
        public static async Task ValidarAsync(base_nuevaContext context, List<TintaSolicitudTransicionDto> transiciones, List<string> errores)
        {
            var estadosRequerimiento = await TintaHelper.ObtenerEstadosAsync(context, TintaEstados.TipoReporteRequerimiento);
            for (var i = 0; i < transiciones.Count; i++)
            {
                var t = transiciones[i];
                var campo = $"requerimientos[{i}]";
                if (t == null)
                {
                    errores.Add($"{campo} viene vacío");
                    continue;
                }
                if (t.idRequerimiento == null) errores.Add($"{campo}.idRequerimiento es requerido");
                if (t.idEstadoEsperado == null) errores.Add($"{campo}.idEstadoEsperado es requerido");
                TintaHelper.ValidarEstadoNuevo(t.idEstadoNuevo, estadosRequerimiento, $"{campo}.idEstadoNuevo", errores);
                if (t.idEstadoNuevo != null && t.idEstadoPrevio is int previo && !estadosRequerimiento.Contains(previo))
                {
                    errores.Add($"{campo}.idEstadoPrevio {previo} no es un estado de requerimiento de tinta");
                }
                var eventos = t.eventos ?? new List<TintaRequerimientoEventoDto>();
                if (eventos.Count == 0)
                {
                    errores.Add($"{campo}.eventos debe tener al menos un elemento");
                }
                if (t.idRequerimiento is int idReq)
                {
                    var erroresEventos = new List<string>();
                    await TintaHelper.ValidarEventosAsync(context, eventos, idReq, estadosRequerimiento, erroresEventos);
                    errores.AddRange(erroresEventos.Select(e => $"{campo}.{e}"));
                }
            }
            foreach (var repetido in transiciones.Select(t => t?.idRequerimiento).OfType<int>().GroupBy(r => r).Where(g => g.Count() > 1))
            {
                errores.Add($"requerimientos: el requerimiento {repetido.Key} está repetido");
            }
        }

        // Bloquea los requerimientos en orden de id (evita interbloqueos entre solicitudes) y revisa existencia, archivado y estado
        public static async Task<(Dictionary<int, tintaRequerimiento>? requerimientos, ObjectResult? rechazo)> BloquearAsync(base_nuevaContext context,
            List<TintaSolicitudTransicionDto> transiciones)
        {
            var requerimientos = new Dictionary<int, tintaRequerimiento>();
            foreach (var t in transiciones.OrderBy(t => t.idRequerimiento))
            {
                var idReq = t.idRequerimiento!.Value;
                var requerimiento = await TintaHelper.BloquearRequerimientoAsync(context, idReq);
                if (requerimiento == null)
                {
                    return (null, new NotFoundObjectResult(new { mensaje = $"No se encontró el requerimiento con el id {idReq}" }));
                }
                if (requerimiento.archivado)
                {
                    return (null, new ConflictObjectResult(new { mensaje = $"El requerimiento {idReq} está archivado", idRequerimiento = idReq }));
                }
                if (requerimiento.idEstado != t.idEstadoEsperado)
                {
                    return (null, new ConflictObjectResult(new
                    {
                        mensaje = $"El requerimiento {idReq} cambió de estado; actualice e intente de nuevo",
                        idRequerimiento = idReq,
                        idEstadoActual = requerimiento.idEstado
                    }));
                }
                requerimientos[idReq] = requerimiento;
            }
            return (requerimientos, null);
        }

        // Estado nuevo, estado previo (tal como llega cuando hay estado nuevo) y eventos de cada requerimiento
        public static void Aplicar(base_nuevaContext context, List<TintaSolicitudTransicionDto> transiciones, Dictionary<int, tintaRequerimiento> requerimientos,
            string usuario, DateTime ahora)
        {
            foreach (var t in transiciones)
            {
                var requerimiento = requerimientos[t.idRequerimiento!.Value];
                if (t.idEstadoNuevo != null)
                {
                    requerimiento.idEstadoPrevio = t.idEstadoPrevio;
                }
                TintaHelper.RegistrarTransicion(context, requerimiento, t.idEstadoNuevo, t.eventos!, usuario, ahora);
            }
        }
    }
}
