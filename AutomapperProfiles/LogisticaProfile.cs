using AutoMapper;
using Sistema_Produccion_3_Backend.DTO.Logistica.Catalogo;
using Sistema_Produccion_3_Backend.DTO.Logistica.Vehiculo;
using Sistema_Produccion_3_Backend.Models;

namespace Sistema_Produccion_3_Backend.AutomapperProfiles
{
    /// <summary>Mapeos del módulo Logística. Se registra solo con AddMaps en Program.cs.</summary>
    public class LogisticaProfile : Profile
    {
        public LogisticaProfile()
        {
            // Catálogos (lectura con ProjectTo)
            CreateMap<tipoGestionLogistica, TipoGestionLogisticaDto>();
            CreateMap<subtipoGestionLogistica, SubtipoGestionLogisticaDto>();
            CreateMap<conceptoGasto, ConceptoGastoDto>();
            CreateMap<tipoIncidenciaLogistica, TipoIncidenciaLogisticaDto>();
            CreateMap<motivoNoRealizada, MotivoNoRealizadaDto>();
            CreateMap<checklistVehiculo, ChecklistVehiculoDto>();
            CreateMap<parametroLogistica, ParametroLogisticaDto>();
            CreateMap<vehiculo, VehiculoCatalogoDto>();

            // Vehículo (detalle con nombres de usuario resueltos)
            CreateMap<vehiculo, VehiculoDto>()
                .ForMember(d => d.nombreRegistradoPor, o => o.MapFrom(s =>
                    s.registradoPorNavigation.nombres + " " + s.registradoPorNavigation.apellidos))
                .ForMember(d => d.nombreActualizadoPor, o => o.MapFrom(s =>
                    s.actualizadoPorNavigation.nombres + " " + s.actualizadoPorNavigation.apellidos));
        }
    }
}
