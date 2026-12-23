using FluentValidation;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;

namespace Sistema_Produccion_3_Backend.Validators.Logistica
{
    public class CambioEstadoIncidenciaValidator : AbstractValidator<CambioEstadoIncidenciaDto>
    {
        public CambioEstadoIncidenciaValidator()
        {
            RuleFor(x => x.idEstadoNuevo).NotNull().WithMessage("Indica el estado.");
            RuleFor(x => x.comentario).NotEmpty().WithMessage("Escribe un comentario.")
                .MaximumLength(1000).WithMessage("El comentario admite como máximo 1000 caracteres.");
        }
    }
}
