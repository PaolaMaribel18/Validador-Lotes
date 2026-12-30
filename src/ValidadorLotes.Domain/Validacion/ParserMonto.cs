using System.Globalization;
using System.Text.RegularExpressions;

namespace ValidadorLotes.Domain.Validacion;

public readonly record struct ResultadoParseoMonto(
    bool EsFormatoValido,
    decimal? Valor,
    int CantidadDecimales);

public static partial class ParserMonto
{
    [GeneratedRegex(@"^-?[0-9]+(\.[0-9]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex FormatoMontoRegex();

    public static ResultadoParseoMonto IntentarParsear(string? montoRaw)
    {
        string texto = montoRaw?.Trim() ?? string.Empty;
        if (!FormatoMontoRegex().IsMatch(texto))
        {
            return new ResultadoParseoMonto(false, null, 0);
        }

        if (!decimal.TryParse(
                texto,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out decimal valor))
        {
            return new ResultadoParseoMonto(false, null, 0);
        }

        int indicePunto = texto.IndexOf('.');
        int cantidadDecimales = indicePunto >= 0 ? texto.Length - indicePunto - 1 : 0;

        return new ResultadoParseoMonto(true, valor, cantidadDecimales);
    }
}
