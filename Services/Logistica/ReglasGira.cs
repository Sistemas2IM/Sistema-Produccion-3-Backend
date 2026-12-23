using System.Globalization;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gestion;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    /// <summary>Lo que se necesita para validar una gira. Las gestiones van en el orden de visita.</summary>
    public sealed record GiraAValidar(
        DateOnly Fecha,
        TimeOnly HoraSalida,
        TimeOnly? HoraRetorno,
        decimal FondoCajaChica,
        int IdVehiculo,
        string CodigoVehiculo,
        decimal CapacidadKg,
        bool Restringido,
        IReadOnlyList<GestionLogisticaListaDto> Gestiones);

    public sealed record FranjaRestringida(int DiaSemana, TimeOnly Inicio, TimeOnly Fin);

    public sealed record ResultadoGira(List<string> Bloqueos, List<string> Avisos);

    /// <summary>
    /// Reglas para confirmar una gira. Sin acceso a la base. Son las mismas de validarGira en el escritorio
    /// (utils/logistica.utility.js), que las muestra mientras se arma la gira: si cambia una, cambia la otra.
    /// </summary>
    public static class ReglasGira
    {
        private const int MinutosPorDia = 1440;
        private static readonly CultureInfo Formato = CultureInfo.InvariantCulture;
        private static readonly string[] Dias = { "Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb" };

        public static ResultadoGira Validar(GiraAValidar gira, IReadOnlyList<FranjaRestringida> restriccion, int duracionTrasladoMin)
        {
            var bloqueos = new List<string>();
            var avisos = new List<string>();
            var gestiones = gira.Gestiones;

            if (gestiones.Count == 0) bloqueos.Add("La gira no tiene gestiones.");

            var carga = gestiones.Sum(g => g.pesoKg ?? 0m);
            if (gira.CapacidadKg <= 0)
                bloqueos.Add("El vehículo no tiene peso máximo registrado en el catálogo.");
            else if (carga > gira.CapacidadKg)
                bloqueos.Add($"La carga ({Kg(carga)}) supera el peso máximo del {gira.CodigoVehiculo} ({Kg(gira.CapacidadKg)}) por {Kg(carga - gira.CapacidadKg)}.");

            var caja = gestiones.Sum(PagoCajaChica);
            if (caja > gira.FondoCajaChica)
                bloqueos.Add($"Los pagos con caja chica ({Moneda(caja)}) superan el fondo de la gira ({Moneda(gira.FondoCajaChica)}).");

            for (var i = 0; i < gestiones.Count; i++)
            {
                var g = gestiones[i];
                if (g.vehiculoQuedaEnTaller == true && g.idVehiculoMantenimiento == gira.IdVehiculo && i < gestiones.Count - 1)
                    bloqueos.Add($"{g.codigo}: el {gira.CodigoVehiculo} queda en el taller y hay paradas después. Muévela al final.");
                if (g.idSubtipo == SubtipoGestion.ContraQuedan && g.fechaCompromiso > gira.Fecha)
                    avisos.Add($"{g.codigo}: el quedan se puede cobrar desde el {Fecha(g.fechaCompromiso.Value)}.");
            }

            if (gira.Restringido) EvaluarRestriccion(gira, restriccion, duracionTrasladoMin, bloqueos, avisos);
            return new ResultadoGira(bloqueos, avisos);
        }

        /// <summary>Monto que el motorista debe cobrar en la gestión.</summary>
        public static decimal PorCobrar(int idTipoGestion, string? modalidadPago, decimal? montoCobrar, decimal? montoDocumento) =>
            idTipoGestion == TipoGestion.Cobro ||
            (idTipoGestion == TipoGestion.Entrega && modalidadPago == ValoresGestion.PagoContado)
                ? montoCobrar ?? montoDocumento ?? 0m
                : 0m;

        /// <summary>Monto que el motorista debe pagar con la caja chica de la gira.</summary>
        public static decimal PagoCajaChica(GestionLogisticaListaDto g) =>
            PagoCajaChica(g.idTipoGestion, g.idSubtipo, g.modalidadPago, g.formaPago, g.montoPagar ?? g.montoDocumento);

        public static decimal PagoCajaChica(gestionLogistica g) =>
            PagoCajaChica(g.idTipoGestion, g.idSubtipo, g.modalidadPago, g.formaPago, g.montoPagar ?? g.montoDocumento);

        private static decimal PagoCajaChica(int idTipoGestion, int? idSubtipo, string? modalidadPago, string? formaPago, decimal? monto)
        {
            var paga = idTipoGestion switch
            {
                TipoGestion.Compra or TipoGestion.Mantenimiento =>
                    modalidadPago == ValoresGestion.PagoEnSitio && formaPago != ValoresGestion.FormaCheque,
                TipoGestion.Tramite =>
                    idSubtipo == SubtipoGestion.Permiso && formaPago == ValoresGestion.FormaCajaChica,
                _ => false
            };
            return paga ? monto ?? 0m : 0m;
        }

        /// <summary>Minutos del día en que la gira circula. Sin retorno válido se usa la duración estimada.</summary>
        public static (int inicio, int fin) Intervalo(TimeOnly salida, TimeOnly? retorno, int duracionTrasladoMin)
        {
            var inicio = Minutos(salida);
            return retorno > salida ? (inicio, Minutos(retorno.Value)) : (inicio, inicio + duracionTrasladoMin);
        }

        public static bool SeCruzan((int inicio, int fin) a, (int inicio, int fin) b) => a.inicio < b.fin && a.fin > b.inicio;

        public static string Fecha(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", Formato);

        public static string Hora(int minutos) => $"{minutos / 60:00}:{minutos % 60:00}";

        private static void EvaluarRestriccion(GiraAValidar gira, IReadOnlyList<FranjaRestringida> restriccion,
            int duracionTrasladoMin, List<string> bloqueos, List<string> avisos)
        {
            var (inicio, fin) = Intervalo(gira.HoraSalida, gira.HoraRetorno, duracionTrasladoMin);
            var franjas = restriccion.Where(f => f.DiaSemana == (int)gira.Fecha.DayOfWeek)
                .Select(f => (inicio: Minutos(f.Inicio), fin: Minutos(f.Fin)))
                .OrderBy(f => f.inicio)
                .ToList();
            var mensaje = $"El {gira.CodigoVehiculo} tiene restricción por carga pesada";

            if (!franjas.Any(f => SeCruzan((inicio, fin), f)))
            {
                avisos.Add($"{mensaje}; el horario {Hora(inicio)}–{Hora(fin)} está permitido.");
                return;
            }

            var libre = PrimeraHoraLibre(franjas, inicio, fin - inicio);
            var sugerencia = libre is null ? "" : $" Primer horario permitido: {Hora(libre.Value)}–{Hora(libre.Value + fin - inicio)}.";
            var horario = string.Join(" y ", franjas.Select(f => $"{Hora(f.inicio)}–{Hora(f.fin)}"));
            bloqueos.Add($"{mensaje} ({Dias[(int)gira.Fecha.DayOfWeek]} {horario}) y la gira circula de {Hora(inicio)} a {Hora(fin)}.{sugerencia}");
        }

        private static int? PrimeraHoraLibre(List<(int inicio, int fin)> franjas, int desde, int duracion)
        {
            // Ordenadas por inicio: basta una pasada para saltar cada franja que choque.
            var inicio = desde;
            foreach (var f in franjas)
                if (SeCruzan((inicio, inicio + duracion), f)) inicio = f.fin;
            return inicio + duracion > MinutosPorDia ? null : inicio;
        }

        private static int Minutos(TimeOnly hora) => hora.Hour * 60 + hora.Minute;
        private static string Kg(decimal valor) => valor.ToString("#,##0.##", Formato) + " kg";
        private static string Moneda(decimal valor) => "$" + valor.ToString("N2", Formato);
    }
}
