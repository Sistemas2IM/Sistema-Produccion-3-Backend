using FluentValidation;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;

namespace Sistema_Produccion_3_Backend.Validators.Logistica
{
    /// <summary>Forma y rango. El comentario por diferencias depende de la gira: está en LiquidacionGiraService.</summary>
    public class RecepcionValoresValidator : AbstractValidator<RecepcionValoresDto>
    {
        private const decimal MaxMonto = 9_999_999.99m;

        public RecepcionValoresValidator()
        {
            RuleFor(x => x.efectivoRecibido).NotNull().WithMessage("Indica el efectivo recibido.")
                .InclusiveBetween(0m, MaxMonto).WithMessage("El efectivo recibido no es válido.")
                .Must(m => m is null || decimal.Round(m.Value, 2) == m).WithMessage("El efectivo lleva como máximo dos decimales.");
            RuleFor(x => x.chequesRecibidos).NotNull().WithMessage("Indica los cheques recibidos.")
                .GreaterThanOrEqualTo((short)0).WithMessage("La cantidad de cheques no es válida.");
            RuleFor(x => x.quedanRecibidos).NotNull().WithMessage("Indica los quedan recibidos.")
                .GreaterThanOrEqualTo((short)0).WithMessage("La cantidad de quedan no es válida.");
            RuleFor(x => x.comentario).MaximumLength(500);
        }
    }
}
