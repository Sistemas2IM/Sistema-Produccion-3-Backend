using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    /// <summary>Reglas de la parada que dependen de su gestión. Sin acceso a la base.</summary>
    public static class ReglasParada
    {
        private const double RadioTierraMetros = 6_371_000;

        /// <summary>Valida los valores de una parada realizada y los copia a la parada.</summary>
        public static void AplicarValores(giraGestion parada, gestionLogistica gestion, ResultadoParadaDto dto)
        {
            var esEntrega = gestion.idTipoGestion == TipoGestion.Entrega;
            if (dto.entregaParcial && !esEntrega) throw new LogisticaReglaException("Solo una entrega puede ser parcial.");

            var numero = Limpio(dto.numeroDocumentoValor);
            var montoCobrado = dto.montoCobrado;
            string? forma = null;

            if (esEntrega || gestion.idTipoGestion == TipoGestion.Cobro)
            {
                var porCobrar = PorCobrar(gestion);
                forma = Forma(dto.formaCobro);
                if (forma is null)
                {
                    if (porCobrar > 0) throw new LogisticaReglaException("Indica la forma de cobro.");
                    if (gestion.modalidadPago == ValoresGestion.PagoCredito) forma = ValoresGestion.CobroCredito;
                }

                switch (forma)
                {
                    case ValoresGestion.CobroCredito when porCobrar > 0:
                        throw new LogisticaReglaException("Esta parada tiene un monto por cobrar; no se puede dejar como crédito.");
                    case ValoresGestion.CobroCredito or null:
                        if (montoCobrado > 0) throw new LogisticaReglaException("Indica la forma en que se cobró el monto.");
                        montoCobrado = null;
                        break;
                    case ValoresGestion.CobroQuedan:
                        if (numero is null) throw new LogisticaReglaException("Escribe el número del quedan.");
                        if (dto.fechaPagoQuedan is null) throw new LogisticaReglaException("Escribe la fecha de pago del quedan.");
                        montoCobrado ??= porCobrar > 0 ? porCobrar : gestion.montoDocumento;
                        break;
                    default:
                        if (montoCobrado is null) throw new LogisticaReglaException("Escribe el monto cobrado.");
                        if (forma == ValoresGestion.CobroCheque && numero is null)
                            throw new LogisticaReglaException("Escribe el número del cheque.");
                        break;
                }
            }
            else if (!string.IsNullOrWhiteSpace(dto.formaCobro) || montoCobrado > 0)
                throw new LogisticaReglaException("Este tipo de gestión no lleva cobro.");
            else
                montoCobrado = null;

            if (dto.montoPagado is null && ReglasGira.PagoCajaChica(gestion) > 0)
                throw new LogisticaReglaException("Escribe el monto pagado con caja chica.");
            if (gestion.idTipoGestion == TipoGestion.Compra && numero is null && string.IsNullOrWhiteSpace(dto.comentarioResultado))
                throw new LogisticaReglaException("Escribe el número de la factura o, si no te la dieron, explícalo en el comentario.");
            if (gestion.idTipoGestion == TipoGestion.Tramite && gestion.idSubtipo == SubtipoGestion.Remesa && numero is null)
                throw new LogisticaReglaException("Escribe el número del comprobante de la remesa.");

            parada.formaCobro = forma;
            parada.montoCobrado = montoCobrado;
            parada.montoPagado = dto.montoPagado;
            parada.numeroDocumentoValor = numero;
            parada.fechaPagoQuedan = forma == ValoresGestion.CobroQuedan || gestion.idSubtipo == SubtipoGestion.TramiteQuedan
                ? dto.fechaPagoQuedan : null;
            parada.entregaParcial = dto.entregaParcial;
        }

        /// <summary>
        /// Gestión por el saldo de una entrega parcial: mismo cliente y documento. Peso, bultos y fecha quedan vacíos
        /// porque la app no pregunta cuánto se entregó; los completa el coordinador.
        /// </summary>
        public static gestionLogistica Saldo(gestionLogistica g, decimal? montoCobrado, string codigo, string usuario, DateTime ahora)
        {
            var porCobrar = PorCobrar(g);
            var detalle = $"Saldo de {codigo}. {g.detalle}".Trim();
            return new gestionLogistica
            {
                idTipoGestion = g.idTipoGestion,
                idSubtipo = g.idSubtipo,
                modalidadSalida = g.modalidadSalida,
                sapObjType = g.sapObjType,
                sapDocEntry = g.sapDocEntry,
                sapCardCode = g.sapCardCode,
                tipoDocumento = g.tipoDocumento,
                numeroDocumento = g.numeroDocumento,
                capturaManual = g.capturaManual,
                destinatario = g.destinatario,
                direccion = g.direccion,
                latitud = g.latitud,
                longitud = g.longitud,
                contacto = g.contacto,
                telefonoContacto = g.telefonoContacto,
                detalle = detalle.Length > 500 ? detalle[..500] : detalle,
                instrucciones = g.instrucciones,
                montoDocumento = g.montoDocumento,
                modalidadPago = g.modalidadPago,
                plazoCreditoDias = g.plazoCreditoDias,
                montoCobrar = porCobrar > 0 ? Math.Max(0m, porCobrar - (montoCobrado ?? 0m)) : g.montoCobrar,
                aceptaEfectivo = g.aceptaEfectivo,
                aceptaCheque = g.aceptaCheque,
                aceptaTransferencia = g.aceptaTransferencia,
                esperaQuedan = g.esperaQuedan,
                idEstado = EstadoGestion.Pendiente,
                tipoReporte = TipoReporteLogistica.Gestion,
                registradoPor = usuario,
                fechaRegistro = ahora,
                horarioGestion = g.horarioGestion
                    .Select(h => new horarioGestion { diaSemana = h.diaSemana, horaInicio = h.horaInicio, horaFin = h.horaFin })
                    .ToList()
            };
        }

        /// <summary>Compara solo los dígitos, como la app: el código puede traer guiones o prefijo.</summary>
        public static bool DocumentoCoincide(string? numeroDocumento, string codigo)
        {
            if (string.IsNullOrWhiteSpace(numeroDocumento)) return false;
            var esperado = Digitos(numeroDocumento);
            return esperado.Length > 0
                ? esperado == Digitos(codigo)
                : string.Equals(numeroDocumento.Trim(), codigo.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Metros en línea recta (haversine). null si falta alguna coordenada.</summary>
        public static int? Distancia(decimal? lat1, decimal? lon1, decimal? lat2, decimal? lon2)
        {
            if (lat1 is null || lon1 is null || lat2 is null || lon2 is null) return null;
            static double Rad(decimal grados) => (double)grados * Math.PI / 180;
            var dLat = Rad(lat2.Value - lat1.Value);
            var dLon = Rad(lon2.Value - lon1.Value);
            var a = Math.Pow(Math.Sin(dLat / 2), 2)
                    + Math.Cos(Rad(lat1.Value)) * Math.Cos(Rad(lat2.Value)) * Math.Pow(Math.Sin(dLon / 2), 2);
            return (int)Math.Round(2 * RadioTierraMetros * Math.Asin(Math.Min(1, Math.Sqrt(a))));
        }

        private static decimal PorCobrar(gestionLogistica g) =>
            ReglasGira.PorCobrar(g.idTipoGestion, g.modalidadPago, g.montoCobrar, g.montoDocumento);

        private static string? Forma(string? valor) =>
            string.IsNullOrWhiteSpace(valor)
                ? null
                : ValoresGestion.FormasCobro.FirstOrDefault(f => string.Equals(f, valor.Trim(), StringComparison.OrdinalIgnoreCase))
                  ?? throw new LogisticaReglaException("La forma de cobro no es válida.");

        private static string Digitos(string texto) => new(texto.Where(char.IsAsciiDigit).ToArray());
        private static string? Limpio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
    }
}
