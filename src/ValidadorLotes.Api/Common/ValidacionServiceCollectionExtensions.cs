using ValidadorLotes.Domain.Validacion;
using ValidadorLotes.Domain.Validacion.Reglas;

namespace ValidadorLotes.Api.Common;

public static class ValidacionServiceCollectionExtensions
{
    public static IServiceCollection AddValidacionDominio(this IServiceCollection services)
    {
        services.AddSingleton(new OpcionesValidacion());

        services.AddSingleton<IReglaValidacionOrden, ReglaIdOrden>();
        services.AddSingleton<IReglaValidacionOrden, ReglaCuentas>();
        services.AddSingleton<IReglaValidacionOrden, ReglaBancoDestino>();
        services.AddSingleton<IReglaValidacionOrden, ReglaMonto>();
        services.AddSingleton<IReglaValidacionOrden, ReglaMoneda>();
        services.AddSingleton<IReglaValidacionOrden, ReglaFechaValor>();
        services.AddSingleton<IReglaValidacionOrden, ReglaIdentificacion>();
        services.AddSingleton<IReglaValidacionOrden, ReglaBeneficiario>();

        services.AddSingleton<ValidadorLote>();

        return services;
    }
}
