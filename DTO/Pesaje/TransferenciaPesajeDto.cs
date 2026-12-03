using System.Text.Json.Serialization;

namespace Sistema_Produccion_3_Backend.DTO.Pesaje
{
    // Campos de transferenciaProceso que existen desde el envío (sin fechaRecepcion, recibidoPor ni cantidadConfirmada),
    // con el dato descriptivo de cada clave foránea y la información de OF destino, proceso destino, material y lote
    public class TransferenciaPesajeDto
    {
        public int idTransferencia { get; set; }

        public int? idLote { get; set; }

        public string? codLote { get; set; }

        public string? unidadDeMedida { get; set; }

        public string? nombreUnidadDeMedida { get; set; }

        public string? tipo { get; set; }

        public string? estado { get; set; }

        public int? idOrigen { get; set; }

        public string? nombreTablero { get; set; }

        public DateTime? fechaEnvio { get; set; }

        public string? enviadoPor { get; set; }

        public string? nombreEnviadoPor { get; set; }

        public int? cantidadEnviada { get; set; }

        public int? idDestino { get; set; }

        public string? nombreTableroDestino { get; set; }

        public int? idMaquina { get; set; }

        public string? maquina { get; set; }

        public string? observaciones { get; set; }

        public int? idProduccion { get; set; }

        public int? areaOrigen { get; set; }

        public string? nombreAreaOrigen { get; set; }

        public int? areaDestino { get; set; }

        public string? nombreAreaDestino { get; set; }

        public int? oFDestino { get; set; }

        public string? cliente { get; set; }

        public string? producto { get; set; }

        public int? idSolicitudOrigen { get; set; }

        public string? idMaterialSAP { get; set; }

        public string? materialDescripcion { get; set; }

        public int? tipoComponente { get; set; }

        public string? nombreTipoComponente { get; set; }

        public int? idPreliminar { get; set; }

        public int? idMotivoFinalizacion { get; set; }

        public string? nombreMotivoFinalizacion { get; set; }

        public string? comentarioFinalizacion { get; set; }

        public int tarimasPesadas { get; set; }

        public MaterialTransferenciaDto? material { get; set; }

        public LoteTransferenciaDto? lote { get; set; }

        // Solo el detalle por id lo llena; en el listado no se serializa
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<PesajeTarimaDto>? tarimas { get; set; }
    }

    public class MaterialTransferenciaDto
    {
        public string? nombreMaterial { get; set; }

        public string? tipo { get; set; }

        public string? marca { get; set; }

        public string? calibre { get; set; }

        public decimal? gramaje { get; set; }
    }

    public class LoteTransferenciaDto
    {
        public decimal? largo { get; set; }

        public decimal? ancho { get; set; }

        public int? cantidadPliegos { get; set; }
    }
}
