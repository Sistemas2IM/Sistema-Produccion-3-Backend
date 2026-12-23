using FluentValidation;
using Sistema_Produccion_3_Backend.DTO.Logistica.Vehiculo;

namespace Sistema_Produccion_3_Backend.Validators.Logistica
{
    // Límites de la tabla vehiculo: codigo 20, placa 15, tipo 60, capacidadKg numeric(10,2), capacidadTanqueGal numeric(6,2).
    internal static class ReglasVehiculo
    {
        public const decimal MaxKg = 99_999_999.99m;
        public const decimal MaxGalones = 9_999.99m;
    }

    public class AddVehiculoValidator : AbstractValidator<AddVehiculoDto>
    {
        public AddVehiculoValidator()
        {
            RuleFor(x => x.codigo).NotEmpty().WithMessage("El código es obligatorio.")
                .MaximumLength(20).WithMessage("El código admite hasta 20 caracteres.");
            RuleFor(x => x.placa).NotEmpty().WithMessage("La placa es obligatoria.")
                .MaximumLength(15).WithMessage("La placa admite hasta 15 caracteres.");
            RuleFor(x => x.tipo).MaximumLength(60).WithMessage("El tipo admite hasta 60 caracteres.");
            RuleFor(x => x.capacidadKg).GreaterThan(0).WithMessage("La capacidad en kg debe ser mayor que cero.")
                .LessThanOrEqualTo(ReglasVehiculo.MaxKg).WithMessage("La capacidad en kg es demasiado grande.");
            // Obligatoria: sin ella no se puede validar galones <= capacidad del tanque.
            RuleFor(x => x.capacidadTanqueGal).NotNull().WithMessage("La capacidad del tanque es obligatoria.")
                .GreaterThan(0).WithMessage("La capacidad del tanque debe ser mayor que cero.")
                .LessThanOrEqualTo(ReglasVehiculo.MaxGalones).WithMessage("La capacidad del tanque es demasiado grande.");
        }
    }

    public class UpdateVehiculoValidator : AbstractValidator<UpdateVehiculoDto>
    {
        public UpdateVehiculoValidator()
        {
            RuleFor(x => x.codigo).NotEmpty().WithMessage("El código es obligatorio.")
                .MaximumLength(20).WithMessage("El código admite hasta 20 caracteres.");
            RuleFor(x => x.placa).NotEmpty().WithMessage("La placa es obligatoria.")
                .MaximumLength(15).WithMessage("La placa admite hasta 15 caracteres.");
            RuleFor(x => x.tipo).MaximumLength(60).WithMessage("El tipo admite hasta 60 caracteres.");
            RuleFor(x => x.capacidadKg).GreaterThan(0).WithMessage("La capacidad en kg debe ser mayor que cero.")
                .LessThanOrEqualTo(ReglasVehiculo.MaxKg).WithMessage("La capacidad en kg es demasiado grande.");
            RuleFor(x => x.capacidadTanqueGal).NotNull().WithMessage("La capacidad del tanque es obligatoria.")
                .GreaterThan(0).WithMessage("La capacidad del tanque debe ser mayor que cero.")
                .LessThanOrEqualTo(ReglasVehiculo.MaxGalones).WithMessage("La capacidad del tanque es demasiado grande.");
        }
    }
}
