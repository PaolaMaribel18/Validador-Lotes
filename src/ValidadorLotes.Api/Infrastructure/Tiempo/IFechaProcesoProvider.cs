namespace ValidadorLotes.Api.Infrastructure.Tiempo;

public interface IFechaProcesoProvider
{
    DateOnly ObtenerFechaProceso();

    DateTimeOffset ObtenerUtcActual();
}
