using FluentValidation;
using Sistema_Produccion_3_Backend.DTO.Logistica.Gestion;
using Sistema_Produccion_3_Backend.Services.Logistica;

namespace Sistema_Produccion_3_Backend.Validators.Logistica
{
    /// <summary>
    /// Forma y rangos de una gestión (largos y CHECK de gestionLogistica). Lo que depende de la base
    /// (tipo activo, subtipo del tipo, documento SAP libre, permiso de captura manual) lo valida el servicio.
    /// </summary>
    public abstract class GuardarGestionLogisticaValidatorBase<T> : AbstractValidator<T> where T : GuardarGestionLogisticaDto
    {
        private const decimal MaxPeso = 99_999_999.99m;            // numeric(10,2)
        private const decimal MaxMonto = 999_999_999_999_999_999.99m; // numeric(20,2)

        protected GuardarGestionLogisticaValidatorBase()
        {
            RuleFor(x => x.idTipoGestion).GreaterThan(0).WithMessage("El tipo de gestión es obligatorio.");
            RuleFor(x => x.idSubtipo).GreaterThan(0).When(x => x.idSubtipo.HasValue);

            // Documento: SAP (objType + docEntry) o captura manual.
            RuleFor(x => x.sapObjType).NotNull().When(x => !x.capturaManual)
                .WithMessage("Selecciona el documento de SAP o marca la captura manual.");
            RuleFor(x => x.sapDocEntry).NotNull().When(x => !x.capturaManual)
                .WithMessage("Selecciona el documento de SAP o marca la captura manual.");
            RuleFor(x => x.sapObjType).Must(o => o is null || DocumentoSapLogistica.Tablas.ContainsKey(o.Value))
                .WithMessage("El tipo de documento de SAP no es válido para Logística.");
            RuleFor(x => x).Must(x => (x.sapObjType is null) == (x.sapDocEntry is null))
                .WithName("sapDocEntry").WithMessage("El documento de SAP debe llevar tipo y número interno.");
            RuleFor(x => x).Must(x => x.sapObjType is null).When(x => x.capturaManual)
                .WithName("sapObjType").WithMessage("Una gestión de captura manual no lleva documento de SAP.");

            RuleFor(x => x.sapCardCode).MaximumLength(15);
            RuleFor(x => x.tipoDocumento).MaximumLength(30);
            RuleFor(x => x.numeroDocumento).MaximumLength(30);

            RuleFor(x => x.destinatario).NotEmpty().WithMessage("El destinatario es obligatorio.").MaximumLength(200);
            RuleFor(x => x.direccion).MaximumLength(300);
            RuleFor(x => x.contacto).MaximumLength(150);
            RuleFor(x => x.telefonoContacto).MaximumLength(30);
            RuleFor(x => x.detalle).MaximumLength(500);
            RuleFor(x => x.instrucciones).MaximumLength(1000);
            RuleFor(x => x.bultos).MaximumLength(100);

            RuleFor(x => x.latitud).InclusiveBetween(-90m, 90m).When(x => x.latitud.HasValue);
            RuleFor(x => x.longitud).InclusiveBetween(-180m, 180m).When(x => x.longitud.HasValue);
            RuleFor(x => x).Must(x => x.latitud.HasValue == x.longitud.HasValue)
                .WithName("longitud").WithMessage("La ubicación debe llevar latitud y longitud.");

            RuleFor(x => x.pesoKg).InclusiveBetween(0m, MaxPeso).When(x => x.pesoKg.HasValue);
            RuleFor(x => x.montoDocumento).InclusiveBetween(0m, MaxMonto).When(x => x.montoDocumento.HasValue);
            RuleFor(x => x.montoCobrar).InclusiveBetween(0m, MaxMonto).When(x => x.montoCobrar.HasValue);
            RuleFor(x => x.montoPagar).InclusiveBetween(0m, MaxMonto).When(x => x.montoPagar.HasValue);
            RuleFor(x => x.plazoCreditoDias).GreaterThan((short)0).When(x => x.plazoCreditoDias.HasValue);

            RuleFor(x => x.modalidadPago).Must(v => Permitido(v, ValoresGestion.ModalidadesPago))
                .WithMessage("La modalidad de pago no es válida.");
            RuleFor(x => x.formaPago).Must(v => Permitido(v, ValoresGestion.FormasPago))
                .WithMessage("La forma de pago debe ser Cheque o Caja chica.");
            RuleFor(x => x.accionQuedan).Must(v => Permitido(v, ValoresGestion.AccionesQuedan))
                .WithMessage("La acción del quedan debe ser Entregar o Retirar.");

            RuleFor(x => x.idVehiculoMantenimiento).GreaterThan(0).When(x => x.idVehiculoMantenimiento.HasValue);

            RuleFor(x => x.horario).NotNull().WithMessage("Envía el horario (vacío si no tiene).");
            RuleForEach(x => x.horario).ChildRules(franja =>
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
            RuleFor(x => x.horario)
                .Must(h => HoraLogistica.SinTraslapes(h.Select(f => (f.diaSemana, (string?)f.horaInicio, (string?)f.horaFin))))
                .When(x => x.horario is not null)
                .WithMessage("Hay franjas del horario repetidas o que se traslapan el mismo día.");

            RuleForEach(x => x.entregasPt).ChildRules(e =>
            {
                e.RuleFor(i => i.idEntregaPt).GreaterThan(0);
                e.RuleFor(i => i.cantidad).GreaterThanOrEqualTo(0m).When(i => i.cantidad.HasValue);
            }).When(x => x.entregasPt is not null);
            RuleFor(x => x.entregasPt)
                .Must(l => l!.Select(i => i.idEntregaPt).Distinct().Count() == l!.Count)
                .When(x => x.entregasPt is not null)
                .WithMessage("Hay entregas de PT repetidas.");
        }

        protected static bool Permitido(string? valor, string[] permitidos) =>
            string.IsNullOrWhiteSpace(valor) ||
            permitidos.Any(p => string.Equals(p, valor.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public class AddGestionLogisticaValidator : GuardarGestionLogisticaValidatorBase<AddGestionLogisticaDto>
    {
        public AddGestionLogisticaValidator()
        {
            RuleFor(x => x.modalidadSalida).Must(v => Permitido(v, ValoresGestion.ModalidadesSalida))
                .WithMessage("La modalidad de salida no es válida.");
        }
    }

    public class UpdateGestionLogisticaValidator : GuardarGestionLogisticaValidatorBase<UpdateGestionLogisticaDto>
    {
    }

    public class CancelarGestionValidator : AbstractValidator<CancelarGestionDto>
    {
        public CancelarGestionValidator()
        {
            RuleFor(x => x.motivo).NotEmpty().WithMessage("Indica el motivo de la cancelación.").MaximumLength(500);
        }
    }
}
