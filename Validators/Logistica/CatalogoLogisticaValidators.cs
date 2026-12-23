using System.Globalization;
using FluentValidation;
using Sistema_Produccion_3_Backend.DTO.Logistica.Catalogo;

namespace Sistema_Produccion_3_Backend.Validators.Logistica
{
    public class AddCatalogoItemValidator : AbstractValidator<AddCatalogoItemDto>
    {
        public AddCatalogoItemValidator()
        {
            RuleFor(x => x.nombre).NotEmpty().WithMessage("El nombre es obligatorio.")
                .MaximumLength(60).WithMessage("El nombre admite hasta 60 caracteres.");
            RuleFor(x => x.orden).GreaterThan((short)0).When(x => x.orden.HasValue)
                .WithMessage("El orden debe ser mayor que cero.");
            RuleFor(x => x.idTipoGestion).GreaterThan(0).When(x => x.idTipoGestion.HasValue)
                .WithMessage("El tipo de gestión no es válido.");
        }
    }

    public class UpdateCatalogoItemValidator : AbstractValidator<UpdateCatalogoItemDto>
    {
        public UpdateCatalogoItemValidator()
        {
            RuleFor(x => x.nombre).NotEmpty().WithMessage("El nombre es obligatorio.")
                .MaximumLength(60).WithMessage("El nombre admite hasta 60 caracteres.");
            RuleFor(x => x.orden).GreaterThan((short)0).When(x => x.orden.HasValue)
                .WithMessage("El orden debe ser mayor que cero.");
        }
    }

    /// <summary>Horas de la restricción: "HH:mm" (también acepta "HH:mm:ss").</summary>
    public static class HoraLogistica
    {
        private static readonly string[] Formatos = { "HH:mm", "HH:mm:ss" };

        public static bool TryParse(string? texto, out TimeOnly hora) =>
            TimeOnly.TryParseExact(texto?.Trim(), Formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out hora);

        public static string Formato(TimeOnly hora) => hora.ToString("HH:mm", CultureInfo.InvariantCulture);

        /// <summary>true si no hay franjas repetidas ni traslapadas el mismo día. Ignora las inválidas (las reporta otra regla).</summary>
        public static bool SinTraslapes(IEnumerable<(int dia, string? inicio, string? fin)> franjas)
        {
            var validas = franjas
                .Select(f => (f.dia,
                    ok: TryParse(f.inicio, out var i) & TryParse(f.fin, out var t),
                    inicio: i, fin: t))
                .Where(f => f.ok && f.fin > f.inicio);

            foreach (var dia in validas.GroupBy(f => f.dia))
            {
                var ordenadas = dia.OrderBy(f => f.inicio).ToList();
                for (var k = 1; k < ordenadas.Count; k++)
                    if (ordenadas[k].inicio < ordenadas[k - 1].fin) return false;
            }
            return true;
        }
    }

    public class RestriccionCirculacionValidator : AbstractValidator<List<RestriccionFranjaDto>>
    {
        public RestriccionCirculacionValidator()
        {
            RuleFor(x => x).NotNull().WithMessage("Envía la lista de franjas.");

            RuleForEach(x => x).ChildRules(franja =>
            {
                franja.RuleFor(f => f.diaSemana).InclusiveBetween(0, 6)
                    .WithMessage("El día debe estar entre 0 (domingo) y 6 (sábado).");
                franja.RuleFor(f => f.horaInicio).Must(h => HoraLogistica.TryParse(h, out _))
                    .WithMessage("La hora de inicio debe tener el formato HH:mm.");
                franja.RuleFor(f => f.horaFin).Must(h => HoraLogistica.TryParse(h, out _))
                    .WithMessage("La hora de fin debe tener el formato HH:mm.");
                franja.RuleFor(f => f).Must(f =>
                        !HoraLogistica.TryParse(f.horaInicio, out var inicio) ||
                        !HoraLogistica.TryParse(f.horaFin, out var fin) ||
                        fin > inicio)
                    .WithName("horaFin").WithMessage("La hora de fin debe ser mayor que la de inicio.");
            });

            RuleFor(x => x).Must(SinTraslapes).When(x => x is not null)
                .WithName("franjas").WithMessage("Hay franjas repetidas o que se traslapan el mismo día.");
        }

        private static bool SinTraslapes(List<RestriccionFranjaDto> franjas) =>
            HoraLogistica.SinTraslapes(franjas.Select(f => (f.diaSemana, (string?)f.horaInicio, (string?)f.horaFin)));
    }

    public class ParametrosLogisticaValidator : AbstractValidator<List<ParametroValorDto>>
    {
        public ParametrosLogisticaValidator()
        {
            RuleFor(x => x).NotEmpty().WithMessage("Envía al menos un parámetro.");
            RuleForEach(x => x).ChildRules(p =>
            {
                p.RuleFor(v => v.clave).NotEmpty().WithMessage("La clave es obligatoria.");
                p.RuleFor(v => v.valor)
                    .Must(v => decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) && n > 0)
                    .WithMessage("El valor debe ser un número mayor que cero.")
                    .MaximumLength(100).WithMessage("El valor admite hasta 100 caracteres.");
            });
            RuleFor(x => x).Must(l => l.Select(p => p.clave?.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == l.Count)
                .When(x => x is not null).WithName("parametros").WithMessage("Hay claves repetidas.");
        }
    }
}
