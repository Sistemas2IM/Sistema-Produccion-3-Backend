using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.Tintas;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.Controllers.Tintas
{
    // Reglas compartidas de los endpoints que mueven existencias (T25, T26, T28, T29, T33 y T43):
    // formato y signo de cada movimiento, referencias a filas nuevas del mismo payload y validación de existencia
    public static class TintaMovimientos
    {
        public const string Inicial = "Inicial";
        public const string Entrada = "Entrada";
        public const string Consumo = "Consumo";
        public const string Entrega = "Entrega";
        public const string Devolucion = "Devolución";
        public const string Ajuste = "Ajuste";
        public const string Desecho = "Desecho";

        private const int MaxMotivo = 200;

        private static readonly string[] Positivos = { Inicial, Entrada, Devolucion };
        private static readonly string[] Negativos = { Consumo, Entrega, Desecho };

        // Cuántas filas nuevas trae el payload y si se crea un lote; define qué referencias por posición son válidas
        public sealed record Referencias(int componentes = 0, int devoluciones = 0, int sobrantes = 0, bool loteNuevo = false);

        // Filas nuevas del documento a las que apuntan las referencias por posición
        public sealed class Destinos
        {
            public tintaLote? loteNuevo { get; init; }
            public List<tintaLoteComponente> componentes { get; init; } = new();
            public List<tintaDevolucion> devoluciones { get; init; } = new();
            public List<tintaSobrante> sobrantes { get; init; } = new();
            public tintaEntrega? entrega { get; init; }
            public tintaSolicitudEntrega? entregaBodega { get; init; }
        }

        // Valida formato, signo, referencias y existencia de los ítems; agrega los problemas a errores
        public static async Task ValidarAsync(base_nuevaContext context, List<TintaMovimientoDto> movimientos, Referencias referencias, List<string> errores)
        {
            for (var i = 0; i < movimientos.Count; i++)
            {
                var m = movimientos[i];
                var campo = $"movimientos[{i}]";
                if (m == null)
                {
                    errores.Add($"{campo} viene vacío");
                    continue;
                }

                var tipo = NormalizarTipo(m.tipoMovimiento);
                if (tipo == null)
                {
                    errores.Add($"{campo}.tipoMovimiento debe ser Inicial, Entrada, Consumo, Entrega, Devolución, Ajuste o Desecho");
                }

                // Exactamente un ítem (CK_TINTA_MOVIMIENTO_EXISTENCIA), contando las referencias nuevas
                var items = (m.idTintaBase != null ? 1 : 0) + (m.idLote != null ? 1 : 0) + (m.idSobrante != null ? 1 : 0)
                    + (m.alLoteNuevo == true ? 1 : 0) + (m.indiceSobrante != null ? 1 : 0);
                if (items != 1)
                {
                    errores.Add($"{campo} debe indicar exactamente un ítem: idTintaBase, idLote, idSobrante, alLoteNuevo o indiceSobrante");
                }

                // Signo según el tipo (CK_TINTA_MOVIMIENTO_SIGNO)
                if (m.cantidad is not decimal cantidad)
                {
                    errores.Add($"{campo}.cantidad es requerida");
                }
                else if (tipo != null)
                {
                    if (Positivos.Contains(tipo) && cantidad <= 0) errores.Add($"{campo}.cantidad debe ser positiva en {tipo}");
                    if (Negativos.Contains(tipo) && cantidad >= 0) errores.Add($"{campo}.cantidad debe ser negativa en {tipo}");
                    if (tipo == Ajuste && cantidad == 0) errores.Add($"{campo}.cantidad no puede ser 0 en un Ajuste");
                    if (Math.Abs(cantidad) >= 1_000_000_000) errores.Add($"{campo}.cantidad está fuera de rango");
                }

                // Motivos (CK_TINTA_MOVIMIENTO_MOTIVO)
                if (tipo == Desecho && m.idMotivoDesecho == null)
                {
                    errores.Add($"{campo}.idMotivoDesecho es requerido en un Desecho");
                }
                var motivo = TintaHelper.Limpiar(m.motivo);
                if (tipo == Ajuste && motivo == null)
                {
                    errores.Add($"{campo}.motivo es requerido en un Ajuste");
                }
                if (motivo?.Length > MaxMotivo)
                {
                    errores.Add($"{campo}.motivo no puede exceder {MaxMotivo} caracteres");
                }

                // Referencias por posición a filas nuevas del mismo payload
                if (m.alLoteNuevo == true && !referencias.loteNuevo) errores.Add($"{campo}.alLoteNuevo no aplica en esta acción");
                ValidarIndice(m.indiceComponente, referencias.componentes, $"{campo}.indiceComponente", "componentes", errores);
                ValidarIndice(m.indiceDevolucion, referencias.devoluciones, $"{campo}.indiceDevolucion", "devoluciones", errores);
                ValidarIndice(m.indiceSobrante, referencias.sobrantes, $"{campo}.indiceSobrante", "sobrantes", errores);
            }

            // Existencia de los ítems y motivos que vienen por id
            var bases = movimientos.Where(m => m?.idTintaBase != null).Select(m => m!.idTintaBase!.Value).Distinct().ToList();
            var lotes = movimientos.Where(m => m?.idLote != null).Select(m => m!.idLote!.Value).Distinct().ToList();
            var sobrantes = movimientos.Where(m => m?.idSobrante != null).Select(m => m!.idSobrante!.Value).Distinct().ToList();
            var motivos = movimientos.Where(m => m?.idMotivoDesecho != null).Select(m => m!.idMotivoDesecho!.Value).Distinct().ToList();

            var basesExistentes = (await context.tintaBase.Where(b => bases.Contains(b.idTintaBase)).Select(b => b.idTintaBase).ToListAsync()).ToHashSet();
            var lotesExistentes = (await context.tintaLote.Where(l => lotes.Contains(l.idLote)).Select(l => l.idLote).ToListAsync()).ToHashSet();
            var sobrantesExistentes = (await context.tintaSobrante.Where(s => sobrantes.Contains(s.idSobrante)).Select(s => s.idSobrante).ToListAsync()).ToHashSet();
            var motivosActivos = (await context.tintaMotivoDesecho.Where(d => motivos.Contains(d.idMotivoDesecho) && d.activo).Select(d => d.idMotivoDesecho).ToListAsync()).ToHashSet();

            errores.AddRange(bases.Where(id => !basesExistentes.Contains(id)).Select(id => $"movimientos: la tinta base {id} no existe"));
            errores.AddRange(lotes.Where(id => !lotesExistentes.Contains(id)).Select(id => $"movimientos: el lote {id} no existe"));
            errores.AddRange(sobrantes.Where(id => !sobrantesExistentes.Contains(id)).Select(id => $"movimientos: el sobrante {id} no existe"));
            errores.AddRange(motivos.Where(id => !motivosActivos.Contains(id)).Select(id => $"movimientos: el motivo de desecho {id} no existe o está inactivo"));
        }

        // Compara lo que baja cada ítem existente con su existencia actual, leyendo tintaMovimiento con UPDLOCK, HOLDLOCK
        // para que nadie consuma lo mismo en paralelo. Debe llamarse dentro de la transacción.
        // Devuelve el cuerpo del 409 o null si alcanza
        public static async Task<object?> VerificarExistenciaAsync(base_nuevaContext context, List<TintaMovimientoDto> movimientos)
        {
            var faltantes = new List<object>();
            await Revisar("Base", "idTintaBase", m => m.idTintaBase,
                ids => context.tintaBase.Where(b => ids.Contains(b.idTintaBase)).ToDictionaryAsync(b => b.idTintaBase, b => b.itemCodeSap));
            await Revisar("Lote", "idLote", m => m.idLote,
                ids => context.tintaLote.Where(l => ids.Contains(l.idLote)).ToDictionaryAsync(l => l.idLote, l => l.codigo));
            await Revisar("Sobrante", "idSobrante", m => m.idSobrante,
                ids => context.tintaSobrante.Where(s => ids.Contains(s.idSobrante)).ToDictionaryAsync(s => s.idSobrante, s => s.codigo));

            return faltantes.Count == 0
                ? null
                : new { title = "Existencia insuficiente", status = StatusCodes.Status409Conflict, itemsSinExistencia = faltantes };

            async Task Revisar(string tipoExistencia, string columna, Func<TintaMovimientoDto, int?> item, Func<List<int>, Task<Dictionary<int, string>>> codigos)
            {
                // Solo los ítems cuyo saldo baja en este payload
                var netos = movimientos
                    .Where(m => item(m) != null)
                    .GroupBy(m => item(m)!.Value)
                    .Select(g => new { id = g.Key, neto = g.Sum(m => m.cantidad ?? 0) })
                    .Where(x => x.neto < 0)
                    .ToList();
                if (netos.Count == 0)
                {
                    return;
                }

                var parametros = netos.Select((x, i) => new SqlParameter($"@p{i}", x.id)).ToArray();
                var sql = $"SELECT {columna} AS id, SUM(cantidad) AS total FROM tintaMovimiento WITH (UPDLOCK, HOLDLOCK) " +
                          $"WHERE {columna} IN ({string.Join(",", parametros.Select(p => p.ParameterName))}) GROUP BY {columna}";
                var existencias = (await context.Database.SqlQueryRaw<SaldoItem>(sql, parametros).ToListAsync())
                    .ToDictionary(s => s.id, s => s.total);

                var sinExistencia = netos
                    .Select(x => new { x.id, x.neto, existencia = existencias.GetValueOrDefault(x.id) })
                    .Where(x => x.existencia + x.neto < 0)
                    .ToList();
                if (sinExistencia.Count == 0)
                {
                    return;
                }

                var nombres = await codigos(sinExistencia.Select(x => x.id).ToList());
                faltantes.AddRange(sinExistencia.Select(x => new
                {
                    tipoExistencia,
                    idExistencia = x.id,
                    codigo = nombres.GetValueOrDefault(x.id),
                    existenciaGramos = x.existencia,
                    movimientoGramos = x.neto
                }));
            }
        }

        // Movimiento listo para guardar; las referencias por posición se resuelven con las filas nuevas del documento
        public static tintaMovimiento Crear(TintaMovimientoDto m, int? idRequerimiento, string usuario, DateTime fecha, Destinos destinos)
        {
            var movimiento = new tintaMovimiento
            {
                tipoMovimiento = NormalizarTipo(m.tipoMovimiento)!,
                idTintaBase = m.idTintaBase,
                idLote = m.idLote,
                idSobrante = m.idSobrante,
                cantidad = m.cantidad!.Value,
                idMotivoDesecho = m.idMotivoDesecho,
                motivo = TintaHelper.Limpiar(m.motivo),
                idRequerimiento = idRequerimiento,
                fechaMovimiento = fecha,
                registradoPor = usuario,
                fechaRegistro = fecha
            };

            if (m.alLoteNuevo == true) movimiento.idLoteNavigation = destinos.loteNuevo;
            if (m.indiceSobrante is int s) movimiento.idSobranteNavigation = destinos.sobrantes[s];
            if (m.indiceComponente is int c) movimiento.idLoteComponenteNavigation = destinos.componentes[c];
            if (m.indiceDevolucion is int d) movimiento.idDevolucionNavigation = destinos.devoluciones[d];
            if (destinos.entrega != null) movimiento.idEntregaNavigation = destinos.entrega;
            if (destinos.entregaBodega != null) movimiento.idEntregaBodegaNavigation = destinos.entregaBodega;

            return movimiento;
        }

        // Acepta el tipo sin importar mayúsculas o tilde y lo devuelve como lo exige CK_TINTA_MOVIMIENTO_TIPO
        public static string? NormalizarTipo(string? tipo) =>
            TintaHelper.Limpiar(tipo)?.ToLowerInvariant().Replace('ó', 'o') switch
            {
                "inicial" => Inicial,
                "entrada" => Entrada,
                "consumo" => Consumo,
                "entrega" => Entrega,
                "devolucion" => Devolucion,
                "ajuste" => Ajuste,
                "desecho" => Desecho,
                _ => null
            };

        private static void ValidarIndice(int? indice, int total, string campo, string arreglo, List<string> errores)
        {
            if (indice is int i && (i < 0 || i >= total))
            {
                errores.Add(total == 0
                    ? $"{campo} no aplica en esta acción"
                    : $"{campo} {i} no existe en {arreglo} (hay {total})");
            }
        }

        // Fila de la consulta de saldo; pública porque EF la materializa por reflexión
        public sealed class SaldoItem
        {
            public int id { get; set; }

            public decimal total { get; set; }
        }
    }
}
