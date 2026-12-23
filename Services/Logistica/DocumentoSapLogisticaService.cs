using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gestion;
using Sistema_Produccion_3_Backend.Models;
using Sistema_Produccion_3_Backend.Services.SAP.HANA;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    public interface IDocumentoSapLogisticaService
    {
        /// <summary>Documentos de SAP con ese DocNum. [] si el número no es válido o no existe.</summary>
        Task<List<DocumentoSapLogisticaDto>> BuscarAsync(int objType, string? numero, CancellationToken ct);
    }

    public class DocumentoSapLogisticaService : IDocumentoSapLogisticaService
    {
        private readonly DocumentoSapLogisticaRepository _sap;
        private readonly base_nuevaContext _context;

        public DocumentoSapLogisticaService(DocumentoSapLogisticaRepository sap, base_nuevaContext context)
        {
            _sap = sap;
            _context = context;
        }

        public async Task<List<DocumentoSapLogisticaDto>> BuscarAsync(int objType, string? numero, CancellationToken ct)
        {
            if (!DocumentoSapLogistica.Tablas.TryGetValue(objType, out var tabla))
                throw new LogisticaReglaException("El tipo de documento de SAP no es válido para Logística.");

            if (!int.TryParse(numero?.Trim(), out var docNum) || docNum <= 0)
                return new List<DocumentoSapLogisticaDto>();

            var documentos = await _sap.BuscarPorNumeroAsync(tabla, docNum, ct);
            if (documentos.Count == 0) return new List<DocumentoSapLogisticaDto>();

            // Gestiones activas que ya tienen alguno de estos documentos (una consulta).
            var entries = documentos.Select(d => d.DocEntry).ToList();
            var vinculadas = await _context.gestionLogistica.AsNoTracking()
                .Where(g => g.sapObjType == objType && g.sapDocEntry != null && entries.Contains(g.sapDocEntry.Value)
                            && !g.cancelado && g.idEstado != EstadoGestion.Cancelada)
                .Select(g => new { docEntry = g.sapDocEntry!.Value, g.idGestion, codigo = g.idTipoGestionNavigation.prefijo + g.idGestion.ToString() })
                .ToListAsync(ct);
            var porEntry = vinculadas.GroupBy(v => v.docEntry).ToDictionary(x => x.Key, x => x.First());

            return documentos.Select(d =>
            {
                porEntry.TryGetValue(d.DocEntry, out var gestion);
                return new DocumentoSapLogisticaDto
                {
                    objType = objType,
                    docEntry = d.DocEntry,
                    numero = d.DocNum.ToString(),
                    serie = d.Serie,
                    cardCode = d.CardCode,
                    cliente = d.CardName ?? Traslado(d),
                    monto = d.DocTotal,
                    moneda = d.DocCur,
                    fecha = d.DocDate,
                    estado = d.Cancelado ? "Cancelado" : d.DocStatus == "C" ? "Cerrado" : "Abierto",
                    idGestionVinculada = gestion?.idGestion,
                    gestionVinculada = gestion?.codigo
                };
            }).ToList();
        }

        private static string? Traslado(DocumentoSapCabecera d) =>
            d.AlmacenOrigen is null && d.AlmacenDestino is null ? null : $"{d.AlmacenOrigen} → {d.AlmacenDestino}";
    }
}
