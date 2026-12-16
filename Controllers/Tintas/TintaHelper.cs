using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    // Ids de estadosReporte del módulo (tipoReporte 16 requerimiento, 17 intento, 18 solicitud a bodega)
    public static class TintaEstados
    {
        public const int TipoReporteRequerimiento = 16;
        public const int TipoReporteIntento = 17;
        public const int TipoReporteSolicitud = 18;

        public const int RequerimientoPendiente = 37;
        public const int RequerimientoCerrada = 45;
        public const int RequerimientoCancelada = 47;

        public const int IntentoBorrador = 48;
        public const int IntentoEnviado = 49;
        public const int IntentoAprobado = 50;
        public const int IntentoRechazado = 51;

        public const int SolicitudEntregada = 55;
    }

    // Ids de tipoEventoBitacora que usa la bitácora de requerimientos de tinta
    public static class TintaEventos
    {
        public const int Creacion = 1;
    }

    public static class TintaHelper
    {
        public const string MensajeUsuarioInvalido = "usuario no existe o está inactivo";

        // Devuelve el user si existe y está activo; si no, null
        public static async Task<string?> ObtenerUsuarioActivoAsync(base_nuevaContext context, string? user)
        {
            var valor = user?.Trim();
            if (string.IsNullOrEmpty(valor))
            {
                return null;
            }

            return await context.usuario
                .AsNoTracking()
                .Where(u => u.user == valor && u.status == true)
                .Select(u => u.user)
                .FirstOrDefaultAsync();
        }

        // Carga el requerimiento (con seguimiento) y bloquea su fila hasta el commit: dos acciones sobre
        // el mismo requerimiento se serializan aquí y la segunda ve el estado que dejó la primera.
        // Debe llamarse dentro de una transacción.
        public static Task<tintaRequerimiento?> BloquearRequerimientoAsync(base_nuevaContext context, int idRequerimiento) =>
            context.tintaRequerimiento
                .FromSqlInterpolated($"SELECT * FROM tintaRequerimiento WITH (UPDLOCK, HOLDLOCK) WHERE idRequerimiento = {idRequerimiento}")
                .FirstOrDefaultAsync();

        // Ids de estadosReporte de un tipo de reporte (16 requerimiento, 17 intento, 18 solicitud)
        public static async Task<HashSet<int>> ObtenerEstadosAsync(base_nuevaContext context, int tipoReporte) =>
            (await context.estadosReporte
                .AsNoTracking()
                .Where(e => e.tipoReporte == tipoReporte)
                .Select(e => e.idEstadoReporte)
                .ToListAsync()).ToHashSet();

        // Valida los eventos de bitácora que manda el frontend y agrega a errores los problemas encontrados
        public static async Task ValidarEventosAsync(base_nuevaContext context, List<TintaRequerimientoEventoDto> eventos,
            int idRequerimiento, HashSet<int> estadosRequerimiento, List<string> errores)
        {
            var tiposEvento = eventos.Where(e => e?.idTipoEvento != null).Select(e => e!.idTipoEvento!.Value).Distinct().ToList();
            var tiposEventoActivos = (await context.tipoEventoBitacora
                .AsNoTracking()
                .Where(t => tiposEvento.Contains(t.idTipoEvento) && t.activo)
                .Select(t => t.idTipoEvento)
                .ToListAsync()).ToHashSet();
            var lotesEvento = eventos.Where(e => e?.idLote != null).Select(e => e!.idLote!.Value).Distinct().ToList();
            var lotesExistentes = (await context.tintaLote
                .AsNoTracking()
                .Where(l => lotesEvento.Contains(l.idLote))
                .Select(l => l.idLote)
                .ToListAsync()).ToHashSet();
            var intentosEvento = eventos.Where(e => e?.idIntento != null).Select(e => e!.idIntento!.Value).Distinct().ToList();
            var intentosDelRequerimiento = (await context.tintaIntento
                .AsNoTracking()
                .Where(i => intentosEvento.Contains(i.idIntento) && i.idRequerimiento == idRequerimiento)
                .Select(i => i.idIntento)
                .ToListAsync()).ToHashSet();

            for (var i = 0; i < eventos.Count; i++)
            {
                var evento = eventos[i];
                var campo = $"eventos[{i}]";
                if (evento == null)
                {
                    errores.Add($"{campo} viene vacío");
                    continue;
                }
                if (evento.idTipoEvento is not int idTipoEvento)
                {
                    errores.Add($"{campo}.idTipoEvento es requerido");
                }
                else if (!tiposEventoActivos.Contains(idTipoEvento))
                {
                    errores.Add($"{campo}: el tipo de evento {idTipoEvento} no existe o está inactivo");
                }
                if (evento.estadoAnterior is int anterior && !estadosRequerimiento.Contains(anterior))
                {
                    errores.Add($"{campo}.estadoAnterior {anterior} no es un estado de requerimiento de tinta");
                }
                if (evento.estadoNuevo is int nuevo && !estadosRequerimiento.Contains(nuevo))
                {
                    errores.Add($"{campo}.estadoNuevo {nuevo} no es un estado de requerimiento de tinta");
                }
                if (evento.idLote is int idLote && !lotesExistentes.Contains(idLote))
                {
                    errores.Add($"{campo}: el lote {idLote} no existe");
                }
                if (evento.idIntento is int idIntento && !intentosDelRequerimiento.Contains(idIntento))
                {
                    errores.Add($"{campo}: el intento {idIntento} no es de este requerimiento");
                }
            }
        }

        // Evento de bitácora con el usuario y la fecha del servidor
        public static bitacoraRequerimientoTinta CrearEvento(int idRequerimiento, TintaRequerimientoEventoDto evento, string usuario, DateTime fecha) =>
            new()
            {
                idRequerimiento = idRequerimiento,
                idTipoEvento = evento.idTipoEvento!.Value,
                comentario = Limpiar(evento.comentario),
                estadoAnterior = evento.estadoAnterior,
                estadoNuevo = evento.estadoNuevo,
                idIntento = evento.idIntento,
                idLote = evento.idLote,
                usuario = usuario,
                fecha = fecha
            };

        // Carga la solicitud a bodega (con seguimiento) y bloquea su fila hasta el commit. Debe llamarse dentro de una transacción,
        // después de bloquear los requerimientos que se vayan a tocar (mismo orden que el alta, para no interbloquearse)
        public static Task<tintaSolicitud?> BloquearSolicitudAsync(base_nuevaContext context, int idSolicitud) =>
            context.tintaSolicitud
                .FromSqlInterpolated($"SELECT * FROM tintaSolicitud WITH (UPDLOCK, HOLDLOCK) WHERE idSolicitud = {idSolicitud}")
                .FirstOrDefaultAsync();

        // Bloquea el requerimiento y revisa existencia, archivado y estado esperado (debe llamarse dentro de una transacción).
        // Devuelve el requerimiento con seguimiento o la respuesta de rechazo
        public static async Task<(tintaRequerimiento? requerimiento, ObjectResult? rechazo)> BloquearYValidarRequerimientoAsync(
            base_nuevaContext context, int idRequerimiento, int idEstadoEsperado)
        {
            var requerimiento = await BloquearRequerimientoAsync(context, idRequerimiento);
            if (requerimiento == null)
            {
                return (null, new NotFoundObjectResult(new { mensaje = $"No se encontró el requerimiento con el id {idRequerimiento}" }));
            }
            if (requerimiento.archivado)
            {
                return (null, new ConflictObjectResult(new { mensaje = "El requerimiento está archivado" }));
            }
            if (requerimiento.idEstado != idEstadoEsperado)
            {
                return (null, new ConflictObjectResult(new
                {
                    mensaje = "El requerimiento cambió de estado; actualice e intente de nuevo",
                    idEstadoActual = requerimiento.idEstado
                }));
            }

            return (requerimiento, null);
        }

        // El estado nuevo de una acción debe ser de requerimiento y no 45 Cerrada (el cierre tiene su endpoint)
        public static void ValidarEstadoNuevo(int? idEstadoNuevo, HashSet<int> estadosRequerimiento, string campo, List<string> errores)
        {
            if (idEstadoNuevo is int estado && (estado == TintaEstados.RequerimientoCerrada || !estadosRequerimiento.Contains(estado)))
            {
                errores.Add($"{campo} {estado} no es un estado válido para esta acción");
            }
        }

        // Estado nuevo (si viene), auditoría y eventos. Los eventos sin idIntento se ligan a idIntento
        // y los marcados con alLoteNuevo al lote que se crea en la misma llamada
        public static void RegistrarTransicion(base_nuevaContext context, tintaRequerimiento requerimiento, int? idEstadoNuevo,
            List<TintaRequerimientoEventoDto> eventos, string usuario, DateTime fecha, int? idIntento = null, tintaLote? loteNuevo = null)
        {
            if (idEstadoNuevo is int estado)
            {
                requerimiento.idEstado = estado;
            }
            requerimiento.actualizadoPor = usuario;
            requerimiento.fechaActualizacion = fecha;

            foreach (var evento in eventos)
            {
                var registro = CrearEvento(requerimiento.idRequerimiento, evento, usuario, fecha);
                registro.idIntento ??= idIntento;
                if (evento.alLoteNuevo == true && loteNuevo != null)
                {
                    registro.idLoteNavigation = loteNuevo;
                }
                context.bitacoraRequerimientoTinta.Add(registro);
            }
        }

        // Texto vacío o solo espacios se guarda como null
        public static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        // procesoImpresora guarda los pliegos como texto
        public static decimal? ConvertirPliegos(string? texto) =>
            decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out var pliegos) ? pliegos : null;

        // material.idMaterial usa otra intercalación (SQL_Latin1_General_CP1_CI_AS) que procesoOf.idMaterial,
        // por eso se consulta aparte forzando la de la base
        public static async Task<Dictionary<string, string>> ObtenerNombresMaterialAsync(base_nuevaContext context, IEnumerable<string?> idsMaterial)
        {
            var ids = idsMaterial
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!)
                .Distinct()
                .ToList();

            if (ids.Count == 0)
            {
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            return (await context.material
                    .AsNoTracking()
                    .Where(m => ids.Contains(EF.Functions.Collate(m.idMaterial, "Modern_Spanish_CI_AS")))
                    .Select(m => new { m.idMaterial, m.nombreMaterial })
                    .ToListAsync())
                .GroupBy(m => m.idMaterial, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().nombreMaterial, StringComparer.OrdinalIgnoreCase);
        }
    }
}
