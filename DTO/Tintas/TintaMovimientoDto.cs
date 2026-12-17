namespace Sistema_Produccion_3_Backend.DTO.Tintas
{
    // Movimiento de existencia que arma el frontend (común a T25, T26, T28, T29, T33 y T43).
    // Las filas que nacen en la misma llamada se referencian por su posición en el payload
    public class TintaMovimientoDto
    {
        // Inicial, Entrada, Consumo, Entrega, Devolución, Ajuste o Desecho
        public string? tipoMovimiento { get; set; }

        // Exactamente uno de idTintaBase, idLote, idSobrante, alLoteNuevo o indiceSobrante
        public int? idTintaBase { get; set; }

        public int? idLote { get; set; }

        public int? idSobrante { get; set; }

        // Gramos con signo: positivo en Inicial, Entrada y Devolución; negativo en Consumo, Entrega y Desecho
        public decimal? cantidad { get; set; }

        // Obligatorio en Desecho
        public int? idMotivoDesecho { get; set; }

        // Obligatorio en Ajuste
        public string? motivo { get; set; }

        // Posición (desde 0) de un componente, devolución o sobrante nuevo del mismo payload
        public int? indiceComponente { get; set; }

        public int? indiceDevolucion { get; set; }

        public int? indiceSobrante { get; set; }

        // true para el lote que se crea en la misma llamada
        public bool? alLoteNuevo { get; set; }
    }

    // Ajuste por conteo físico o carga inicial de un ítem; solo Ajuste e Inicial (T43)
    public class AddTintaMovimientoDto : TintaMovimientoDto
    {
        public string? usuario { get; set; }
    }
}
