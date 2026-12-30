using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Domain.Validacion.Reglas;

public sealed class ReglaMoneda : IReglaValidacionOrden
{
    public IEnumerable<MotivoRechazo> Validar(ContextoValidacionOrden contexto)
    {
        string moneda = contexto.Orden.Moneda?.Trim() ?? string.Empty;

        if (!contexto.Opciones.MonedasPermitidas.Contains(moneda))
        {
            string permitidas = string.Join(", ", contexto.Opciones.MonedasPermitidas);
            yield return new MotivoRechazo(
                CodigosErrorValidacion.MonedaInvalida,
                $"La moneda '{moneda}' no es válida. Monedas permitidas: {permitidas}.");
        }
    }
}
