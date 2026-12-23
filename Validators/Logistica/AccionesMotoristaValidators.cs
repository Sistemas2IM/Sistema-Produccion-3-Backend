using System.Linq.Expressions;
using FluentValidation;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gestion;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gira;

namespace Sistema_Produccion_3_Backend.Validators.Logistica
{
    /// <summary>
    /// Forma y rango de lo que envía la app. Lo que depende de la gira o de la gestión está en
    /// AccionesMotoristaService y ReglasParada. Los que llegan en multipart los llama el controlador.
    /// </summary>
    public abstract class RegistroDispositivoValidatorBase<T> : AbstractValidator<T> where T : RegistroDispositivoDto
    {
        private const decimal MaxMonto = 9_999_999.99m;
        private const decimal MaxGalones = 9_999.99m;

        protected RegistroDispositivoValidatorBase()
        {
            RuleFor(x => x.uuidDispositivo).Must(u => u.HasValue && u != Guid.Empty)
                .WithMessage("Falta el identificador del dispositivo (uuidDispositivo).");
        }

        protected void Monto(Expression<Func<T, decimal?>> campo) =>
            RuleFor(campo).InclusiveBetween(0m, MaxMonto).WithMessage("El monto no es válido.");

        protected void Combustible(Expression<Func<T, int?>> km, Expression<Func<T, decimal?>> galones,
            Expression<Func<T, decimal?>> monto, Expression<Func<T, decimal?>> nivel)
        {
            RuleFor(km).NotNull().WithMessage("Escribe el kilometraje del tablero.")
                .GreaterThanOrEqualTo(0).WithMessage("El kilometraje no es válido.");
            RuleFor(galones).InclusiveBetween(0m, MaxGalones).WithMessage("Los galones no son válidos.");
            Monto(monto);
            RuleFor(nivel).NotNull().WithMessage("Indica el nivel del tanque.")
                .InclusiveBetween(0m, 100m).WithMessage("El nivel del tanque va de 0 a 100 %.");
        }
    }

    public class ConfirmarCargaValidator : RegistroDispositivoValidatorBase<ConfirmarCargaDto>
    {
        public ConfirmarCargaValidator() =>
            RuleFor(x => x.idsParadaCargada).NotEmpty().WithMessage("Envía las paradas revisadas.");
    }

    public class ArranqueValidator : RegistroDispositivoValidatorBase<ArranqueDto>
    {
        public ArranqueValidator() =>
            Combustible(x => x.kmInicial, x => x.galonesSalida, x => x.montoCombustibleSalida, x => x.nivelCombustibleSalida);
    }

    public class CierreGiraValidator : RegistroDispositivoValidatorBase<CierreGiraDto>
    {
        public CierreGiraValidator() =>
            Combustible(x => x.kmFinal, x => x.galonesRetorno, x => x.montoCombustibleRetorno, x => x.nivelCombustibleRetorno);
    }

    public class LlegadaValidator : RegistroDispositivoValidatorBase<LlegadaDto>
    {
        public LlegadaValidator()
        {
            RuleFor(x => x.longitud).Must((x, _) => x.latitud.HasValue == x.longitud.HasValue)
                .WithMessage("Envía la latitud y la longitud, o ninguna.");
            RuleFor(x => x.latitud).InclusiveBetween(-90m, 90m).WithMessage("La latitud no es válida.");
            RuleFor(x => x.longitud).InclusiveBetween(-180m, 180m).WithMessage("La longitud no es válida.");
        }
    }

    public class VerificarDocumentoValidator : RegistroDispositivoValidatorBase<VerificarDocumentoDto>
    {
        public VerificarDocumentoValidator() =>
            RuleFor(x => x.codigo).NotEmpty().WithMessage("Escribe o escanea el número del documento.").MaximumLength(500);
    }

    public class ResultadoParadaValidator : RegistroDispositivoValidatorBase<ResultadoParadaDto>
    {
        public ResultadoParadaValidator()
        {
            RuleFor(x => x.realizada).NotNull().WithMessage("Indica si la parada se realizó.");
            RuleFor(x => x.idMotivoNoRealizada).NotNull().When(x => x.realizada == false)
                .WithMessage("Indica el motivo por el que no se realizó.");
            RuleFor(x => x.entregaParcial).Equal(false).When(x => x.realizada == false)
                .WithMessage("Una parada no realizada no puede ser entrega parcial.");
            RuleFor(x => x.nombreReceptor).MaximumLength(150);
            RuleFor(x => x.numeroDocumentoValor).MaximumLength(30);
            RuleFor(x => x.comentarioResultado).MaximumLength(500);
            Monto(x => x.montoCobrado);
            Monto(x => x.montoPagado);
        }
    }

    public class AddGastoGiraValidator : RegistroDispositivoValidatorBase<AddGastoGiraDto>
    {
        public AddGastoGiraValidator()
        {
            RuleFor(x => x.idConcepto).GreaterThan(0).WithMessage("Elige el concepto del gasto.");
            RuleFor(x => x.monto).Must(m => m > 0m).WithMessage("El monto debe ser mayor que cero.");
            Monto(x => x.monto);
            RuleFor(x => x.descripcion).MaximumLength(100);
        }
    }

    public class AddIncidenciaGiraValidator : RegistroDispositivoValidatorBase<AddIncidenciaGiraDto>
    {
        public AddIncidenciaGiraValidator()
        {
            RuleFor(x => x.idTipoIncidencia).GreaterThan(0).WithMessage("Elige el tipo de incidencia.");
            RuleFor(x => x.descripcion).MaximumLength(1000);
        }
    }

    public class PasarPendientesValidator : AbstractValidator<PasarPendientesDto>
    {
        public PasarPendientesValidator() =>
            RuleFor(x => x.pasarPendientes).NotNull().WithMessage("Indica si las no realizadas vuelven a pendientes.");
    }

    public class ReintentarGestionValidator : AbstractValidator<ReintentarGestionDto>
    {
        public ReintentarGestionValidator()
        {
            RuleFor(x => x.fechaCompromiso).Must(f => f >= DateOnly.FromDateTime(DateTime.Now))
                .When(x => x.fechaCompromiso.HasValue).WithMessage("La nueva fecha no puede ser anterior a hoy.");
            RuleFor(x => x.comentario).MaximumLength(500);
        }
    }
}
