using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gestion;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Services.Logistica
{
    internal static class GiraContextExtensions
    {
        private const string ParametroDuracion = "duracionTrasladoMin";

        /// <summary>
        /// Lee la gira y la bloquea hasta el final de la transacción: dos cambios a la misma gira van uno tras otro.
        /// Llamar siempre dentro de una transacción.
        /// </summary>
        public static async Task<giraRuta> BloquearGiraAsync(this base_nuevaContext context, int idGira, CancellationToken ct) =>
            (await context.giraRuta
                .FromSqlInterpolated($"SELECT * FROM dbo.giraRuta WITH (UPDLOCK, ROWLOCK) WHERE idGira = {idGira}")
                .ToListAsync(ct))
            .FirstOrDefault() ?? throw new LogisticaNoEncontradoException("La gira no existe.");

        /// <summary>Bloqueos y avisos de la gira con sus gestiones, en el orden de visita.</summary>
        public static async Task<(ResultadoGira resultado, int duracion)> ValidarGiraAsync(this base_nuevaContext context, giraRuta gira,
            IReadOnlyList<GestionLogisticaListaDto> gestiones, CancellationToken ct)
        {
            var vehiculo = await context.vehiculo.AsNoTracking().FirstAsync(v => v.idVehiculo == gira.idVehiculo, ct);
            var restriccion = await context.restriccionCirculacion.AsNoTracking()
                .Where(r => r.activo)
                .Select(r => new FranjaRestringida(r.diaSemana, r.horaInicio, r.horaFin))
                .ToListAsync(ct);
            var valor = await context.parametroLogistica.AsNoTracking()
                .Where(p => p.clave == ParametroDuracion).Select(p => p.valor).FirstOrDefaultAsync(ct);
            var duracion = decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) ? (int)n : 0;

            var resultado = ReglasGira.Validar(
                new GiraAValidar(gira.fechaGira, gira.horaSalida, gira.horaRetorno, gira.fondoCajaChica, gira.idVehiculo,
                    vehiculo.codigo, vehiculo.capacidadKg, vehiculo.restringido, gestiones),
                restriccion, duracion);
            return (resultado, duracion);
        }

        /// <summary>Último kilometraje del vehículo en sus otras giras. null si no tiene.</summary>
        public static Task<int?> UltimoKmAsync(this base_nuevaContext context, int idVehiculo, int idGira, CancellationToken ct) =>
            context.giraRuta
                .Where(g => g.idVehiculo == idVehiculo && g.idGira != idGira && !g.cancelado)
                .MaxAsync(g => g.kmFinal ?? g.kmInicial, ct);

        /// <summary>Eventos en orden, con los nombres resueltos.</summary>
        public static Task<List<BitacoraGiraDto>> ListarEventosAsync(this IQueryable<bitacoraGira> eventos, CancellationToken ct) =>
            eventos.AsNoTracking()
                .OrderBy(b => b.fecha).ThenBy(b => b.idEvento)
                .Select(b => new BitacoraGiraDto
                {
                    idEvento = b.idEvento,
                    idGira = b.idGira,
                    idGiraGestion = b.idGiraGestion,
                    idIncidencia = b.idIncidencia,
                    idTipoEvento = b.idTipoEvento,
                    nombreTipoEvento = b.idTipoEventoNavigation.nombre,
                    comentario = b.comentario,
                    estadoAnterior = b.estadoAnterior,
                    estadoNuevo = b.estadoNuevo,
                    usuario = b.usuario,
                    nombreUsuario = ((b.usuarioNavigation.nombres ?? "") + " " + (b.usuarioNavigation.apellidos ?? "")).Trim(),
                    fecha = b.fecha
                })
                .ToListAsync(ct);
    }
}
