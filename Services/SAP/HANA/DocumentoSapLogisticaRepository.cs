using System.Data;
using Sap.Data.Hana;

namespace Sistema_Produccion_3_Backend.Services.SAP.HANA
{
    /// <summary>Cabecera de un documento de SAP B1 (OINV, ODLN, OPOR, OWTR u OWTQ).</summary>
    public class DocumentoSapCabecera
    {
        public int DocEntry { get; set; }
        public int DocNum { get; set; }
        public string? Serie { get; set; }
        public string? CardCode { get; set; }
        public string? CardName { get; set; }
        public string? AlmacenOrigen { get; set; }
        public string? AlmacenDestino { get; set; }
        public decimal DocTotal { get; set; }
        public string? DocCur { get; set; }
        public DateTime? DocDate { get; set; }
        public string? DocStatus { get; set; }
        public bool Cancelado { get; set; }
    }

    /// <summary>
    /// Lectura de documentos de SAP para Logística vía ADO.NET de HANA, con parámetros.
    /// No usa la DI API. El nombre de la tabla sale de una lista fija, nunca del cliente.
    /// </summary>
    public class DocumentoSapLogisticaRepository
    {
        // {0} = tabla de la lista blanca. Las cinco tienen las mismas columnas de cabecera.
        private const string Consulta = @"
            SELECT T.""DocEntry"", T.""DocNum"", N.""SeriesName"", T.""CardCode"", T.""CardName"",
                   T.""Filler"", T.""ToWhsCode"", T.""DocTotal"", T.""DocCur"", T.""DocDate"",
                   T.""DocStatus"", T.""CANCELED""
            FROM ""{0}"" T
            LEFT JOIN ""NNM1"" N ON N.""Series"" = T.""Series""
            WHERE T.""DocNum"" = ?
            ORDER BY T.""DocEntry"" DESC
            LIMIT 20";

        private readonly string _connectionString;

        public DocumentoSapLogisticaRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("SapHanaConnection")
                ?? throw new InvalidOperationException("Falta ConnectionStrings:SapHanaConnection.");
        }

        /// <param name="tabla">Tabla de cabecera tomada de DocumentoSapLogistica.Tablas.</param>
        public async Task<List<DocumentoSapCabecera>> BuscarPorNumeroAsync(string tabla, int docNum, CancellationToken ct)
        {
            var resultado = new List<DocumentoSapCabecera>();

            using var cn = new HanaConnection(_connectionString);
            await cn.OpenAsync(ct);
            using var cmd = new HanaCommand(string.Format(Consulta, tabla), cn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = docNum });
            using var r = await cmd.ExecuteReaderAsync(ct);

            while (await r.ReadAsync(ct))
            {
                resultado.Add(new DocumentoSapCabecera
                {
                    DocEntry = Convert.ToInt32(r["DocEntry"]),
                    DocNum = Convert.ToInt32(r["DocNum"]),
                    Serie = Texto(r, "SeriesName"),
                    CardCode = Texto(r, "CardCode"),
                    CardName = Texto(r, "CardName"),
                    AlmacenOrigen = Texto(r, "Filler"),
                    AlmacenDestino = Texto(r, "ToWhsCode"),
                    DocTotal = r["DocTotal"] is DBNull ? 0m : Convert.ToDecimal(r["DocTotal"]),
                    DocCur = Texto(r, "DocCur"),
                    DocDate = r["DocDate"] is DBNull ? null : Convert.ToDateTime(r["DocDate"]),
                    DocStatus = Texto(r, "DocStatus"),
                    Cancelado = Texto(r, "CANCELED") == "Y"
                });
            }

            return resultado;
        }

        private static string? Texto(IDataRecord r, string columna)
        {
            var valor = r[columna];
            if (valor is DBNull) return null;
            var texto = valor.ToString()?.Trim();
            return string.IsNullOrEmpty(texto) ? null : texto;
        }
    }
}
