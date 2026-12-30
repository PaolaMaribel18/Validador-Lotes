using System.Globalization;
using Microsoft.Extensions.Options;

namespace ValidadorLotes.Api.Infrastructure.Tiempo;

public sealed class FechaProcesoProvider : IFechaProcesoProvider
{
    private const string FormatoFecha = "yyyy-MM-dd";
    private static readonly TimeZoneInfo ZonaEcuador = ResolverZonaEcuador();

    private readonly IOptions<ValidacionSettings> _settings;
    private readonly TimeProvider _timeProvider;

    public FechaProcesoProvider(
        IOptions<ValidacionSettings> settings,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _settings = settings;
        _timeProvider = timeProvider;
    }

    public DateOnly ObtenerFechaProceso()
    {
        string? fechaConfigurada = _settings.Value.FechaProceso;
        if (!string.IsNullOrWhiteSpace(fechaConfigurada))
        {
            string valor = fechaConfigurada.Trim();
            if (!DateOnly.TryParseExact(
                    valor,
                    FormatoFecha,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateOnly fecha))
            {
                throw new InvalidOperationException(
                    $"La configuración '{ValidacionSettings.Seccion}:FechaProceso' tiene un valor inválido ('{valor}'). Use el formato {FormatoFecha}.");
            }

            return fecha;
        }

        DateTimeOffset ahoraEcuador = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), ZonaEcuador);
        return DateOnly.FromDateTime(ahoraEcuador.DateTime);
    }

    public DateTimeOffset ObtenerUtcActual() => _timeProvider.GetUtcNow();

    private static TimeZoneInfo ResolverZonaEcuador()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Guayaquil");
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.CreateCustomTimeZone("EC-UTC-5", TimeSpan.FromHours(-5), "Ecuador (UTC-5)", "Ecuador Standard Time");
            }
        }
    }
}
