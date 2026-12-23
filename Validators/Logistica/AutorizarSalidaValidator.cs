using FluentValidation;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;

namespace Sistema_Produccion_3_Backend.Validators.Logistica
{
    /// <summary>
    /// Lo llama el controlador: los datos llegan como JSON dentro de un multipart y la validación automática
    /// no los alcanza.
    /// </summary>
    public class AutorizarSalidaValidator : AbstractValidator<AutorizarSalidaDto>
    {
        public AutorizarSalidaValidator()
        {
            RuleFor(x => x.uuidDispositivo).Must(u => u.HasValue && u != Guid.Empty)
                .WithMessage("Falta el identificador del dispositivo (uuidDispositivo).");

            RuleFor(x => x.idsParadaSinDocumento)
                .Must(l => l!.Distinct().Count() == l!.Count).When(x => x.idsParadaSinDocumento is not null)
                .WithMessage("Hay documentos faltantes repetidos.");
            RuleFor(x => x.observacionDocumentos).NotEmpty().When(x => x.idsParadaSinDocumento is { Count: > 0 })
                .WithMessage("Escribe la observación de los documentos que faltan.");
            RuleFor(x => x.observacionDocumentos).MaximumLength(500);

            RuleFor(x => x.checklist).NotEmpty().WithMessage("Envía el checklist del vehículo.");
            RuleFor(x => x.checklist)
                .Must(l => l!.All(p => p is not null) && l!.Select(p => p.idItem).Distinct().Count() == l!.Count)
                .When(x => x.checklist is not null)
                .WithMessage("El checklist tiene puntos repetidos o vacíos.");
            RuleForEach(x => x.checklist).ChildRules(p =>
            {
                p.RuleFor(i => i.correcto).NotNull().WithMessage("Indica si el punto está bien o tiene falla.");
                p.RuleFor(i => i.observacion).NotEmpty().When(i => i.correcto == false)
                    .WithMessage("Escribe la observación de la falla.");
                p.RuleFor(i => i.observacion).MaximumLength(300);
            }).When(x => x.checklist is not null && x.checklist.All(p => p is not null));
        }
    }
}
