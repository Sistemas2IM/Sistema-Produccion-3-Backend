using FluentValidation;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;

namespace Sistema_Produccion_3_Backend.Validators.Logistica
{
    /// <summary>Forma y rango. Lo que depende de la base (vehículo, motorista, gestiones) está en GiraRutaService.</summary>
    public abstract class GuardarGiraRutaValidatorBase<T> : AbstractValidator<T> where T : GuardarGiraRutaDto
    {
        private const decimal MaxMonto = 999_999_999_999_999_999.99m; // numeric(20,2)

        protected GuardarGiraRutaValidatorBase()
        {
            RuleFor(x => x.fechaGira).NotNull().WithMessage("La fecha de la gira es obligatoria.");
            RuleFor(x => x.horaSalida).Must(h => HoraLogistica.TryParse(h, out _))
                .WithMessage("La hora de salida es obligatoria y debe tener el formato HH:mm.");
            RuleFor(x => x.horaRetorno).Must(h => HoraLogistica.TryParse(h, out _))
                .When(x => !string.IsNullOrWhiteSpace(x.horaRetorno))
                .WithMessage("La hora de retorno debe tener el formato HH:mm.");
            RuleFor(x => x.motorista).NotEmpty().WithMessage("El motorista es obligatorio.").MaximumLength(50);
            RuleFor(x => x.idVehiculo).GreaterThan(0).WithMessage("El vehículo es obligatorio.");
            RuleFor(x => x.zona).MaximumLength(150);
            RuleFor(x => x.fondoCajaChica).InclusiveBetween(0m, MaxMonto).When(x => x.fondoCajaChica.HasValue)
                .WithMessage("El fondo de caja chica no puede ser negativo.");
        }
    }

    public class AddGiraRutaValidator : GuardarGiraRutaValidatorBase<AddGiraRutaDto>
    {
        public AddGiraRutaValidator()
        {
            RuleFor(x => x.idsGestion).Must(IdsGestion.Validos).When(x => x.idsGestion is not null)
                .WithMessage(IdsGestion.Mensaje);
        }
    }

    public class UpdateGiraRutaValidator : GuardarGiraRutaValidatorBase<UpdateGiraRutaDto>
    {
    }

    public class ParadasGiraInputValidator : AbstractValidator<ParadasGiraInputDto>
    {
        public ParadasGiraInputValidator()
        {
            RuleFor(x => x.idsGestion).NotNull().WithMessage("Envía la lista de gestiones (vacía si no lleva).");
            RuleFor(x => x.idsGestion).Must(IdsGestion.Validos).When(x => x.idsGestion is not null)
                .WithMessage(IdsGestion.Mensaje);
        }
    }

    public class CancelarGiraValidator : AbstractValidator<CancelarGiraDto>
    {
        public CancelarGiraValidator()
        {
            RuleFor(x => x.motivo).NotEmpty().WithMessage("Indica el motivo de la cancelación.").MaximumLength(500);
        }
    }

    internal static class IdsGestion
    {
        public const string Mensaje = "La lista de gestiones tiene valores repetidos o no válidos.";

        public static bool Validos(List<int>? ids) =>
            ids is not null && ids.Count <= short.MaxValue && ids.All(i => i > 0) && ids.Distinct().Count() == ids.Count;
    }
}
