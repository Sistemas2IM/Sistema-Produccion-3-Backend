using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    /// <summary>Cálculo de la liquidación. Sin acceso a la base.</summary>
    public static class ReglasLiquidacion
    {
        public static EsperadoLiquidacionDto Calcular(GiraRutaDto gira)
        {
            var realizadas = gira.paradas.Where(p => p.idEstado == EstadoParada.Realizada && p.gestion is not null).ToList();
            var efectivo = realizadas.Where(p => p.formaCobro == ValoresGestion.CobroEfectivo).Sum(p => p.montoCobrado ?? 0m);
            var cajaChica = realizadas.Where(p => ReglasGira.PagoCajaChica(p.gestion!) > 0).Sum(p => p.montoPagado ?? 0m);
            var gastos = gira.gastos.Sum(g => g.monto);
            var sobrante = gira.fondoCajaChica - cajaChica - gastos;

            var documentos = realizadas
                .Where(p => p.formaCobro is ValoresGestion.CobroCheque or ValoresGestion.CobroQuedan)
                .Select(p => new DocumentoValorDto
                {
                    tipo = p.formaCobro!,
                    idGiraGestion = p.idGiraGestion,
                    codigoGestion = p.codigoGestion,
                    destinatario = p.gestion!.destinatario,
                    monto = p.montoCobrado,
                    numeroDocumentoValor = p.numeroDocumentoValor
                })
                .ToList();

            return new EsperadoLiquidacionDto
            {
                efectivo = efectivo,
                cantidadCheques = documentos.Count(d => d.tipo == ValoresGestion.CobroCheque),
                cantidadQuedan = documentos.Count(d => d.tipo == ValoresGestion.CobroQuedan),
                cajaChica = cajaChica,
                gastos = gastos,
                fondo = gira.fondoCajaChica,
                sobrante = sobrante,
                aEntregar = efectivo + sobrante,
                documentos = documentos,
                diferencias = realizadas
                    .Select(p => (p, esperado: ReglasGira.PorCobrar(p.gestion!.idTipoGestion, p.gestion.modalidadPago,
                        p.gestion.montoCobrar, p.gestion.montoDocumento)))
                    .Where(x => HayDiferencia(x.p.idEstado, x.esperado, x.p.formaCobro, x.p.montoCobrado))
                    .Select(x => new DiferenciaCobroDto
                    {
                        idGiraGestion = x.p.idGiraGestion,
                        codigoGestion = x.p.codigoGestion,
                        esperado = x.esperado,
                        cobrado = x.p.montoCobrado ?? 0m
                    })
                    .ToList(),
                cantidadRealizadas = realizadas.Count
            };
        }

        /// <summary>La parada se realizó y se cobró un monto distinto al esperado. Un quedan no es un cobro.</summary>
        public static bool HayDiferencia(int idEstadoParada, decimal esperado, string? formaCobro, decimal? cobrado) =>
            idEstadoParada == EstadoParada.Realizada && esperado > 0 && formaCobro != ValoresGestion.CobroQuedan
            && (cobrado ?? 0m) != esperado;

        /// <summary>Lo que contó caja es lo que debía entregar el motorista.</summary>
        public static bool Cuadra(EsperadoLiquidacionDto esperado, RecepcionValoresDto recibido) =>
            recibido.efectivoRecibido == Math.Max(0m, esperado.aEntregar)
            && recibido.chequesRecibidos == esperado.cantidadCheques
            && recibido.quedanRecibidos == esperado.cantidadQuedan;
    }
}
