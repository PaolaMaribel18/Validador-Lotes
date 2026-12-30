using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Domain.Validacion.Reglas;

public sealed class ReglaCuentas : IReglaValidacionOrden
{
    public IEnumerable<MotivoRechazo> Validar(ContextoValidacionOrden contexto)
    {
        int longitud = contexto.Opciones.LongitudCuenta;
        string origen = contexto.Orden.CuentaOrigen?.Trim() ?? string.Empty;
        string destino = contexto.Orden.CuentaDestino?.Trim() ?? string.Empty;

        if (!EsCuentaValida(origen, longitud))
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.CuentaOrigenInvalida,
                $"La cuenta_origen debe tener exactamente {longitud} dígitos numéricos ASCII.");
        }

        if (!EsCuentaValida(destino, longitud))
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.CuentaDestinoInvalida,
                $"La cuenta_destino debe tener exactamente {longitud} dígitos numéricos ASCII.");
        }

        if (origen.Length > 0 &&
            destino.Length > 0 &&
            string.Equals(origen, destino, StringComparison.Ordinal))
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.CuentasIguales,
                "La cuenta_origen y la cuenta_destino no pueden ser iguales.");
        }
    }

    private static bool EsCuentaValida(string cuenta, int longitudEsperada)
    {
        return cuenta.Length == longitudEsperada && cuenta.All(char.IsAsciiDigit);
    }
}
