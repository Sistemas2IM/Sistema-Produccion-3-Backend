using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Pesaje
{
    public static class PesajeLoteHelper
    {
        // El procesoOrigen del lote es el corte y no tiene OF; las OF salen de la solicitud de materiales,
        // que puede tener varias. Si la solicitud no tiene OF se intenta con el procesoOrigen.
        public static async Task<List<int>> ObtenerOfsAsync(base_nuevaContext context, lotePliego lote)
        {
            if (lote.idSolicitud.HasValue)
            {
                var ofs = await context.solicitudMaterialesOf
                    .Where(s => s.idSolicitud == lote.idSolicitud.Value)
                    .Select(s => s.oF)
                    .Distinct()
                    .OrderBy(o => o)
                    .ToListAsync();

                if (ofs.Count > 0)
                {
                    return ofs;
                }
            }

            if (lote.procesoOrigen.HasValue)
            {
                var of = await context.procesoOf
                    .Where(p => p.idProceso == lote.procesoOrigen.Value)
                    .Select(p => p.oF)
                    .FirstOrDefaultAsync();

                if (of.HasValue)
                {
                    return new List<int> { of.Value };
                }
            }

            return new List<int>();
        }
    }
}
