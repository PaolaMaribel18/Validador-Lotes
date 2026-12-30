using System.Globalization;

namespace ValidadorLotes.Domain.Validacion;

public static class ParserFechaValor
{
    public const string FormatoFecha = "yyyy-MM-dd";

    public static bool IntentarParsear(string? fechaRaw, out DateOnly fecha)
    {
        return DateOnly.TryParseExact(
            fechaRaw?.Trim(),
            FormatoFecha,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out fecha);
    }
}
