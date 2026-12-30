namespace ValidadorLotes.Domain.Identificacion;

public static class ValidadorIdentificacionEcuatoriana
{
    private static readonly int[] CoeficientesModulo10 = [2, 1, 2, 1, 2, 1, 2, 1, 2];
    private static readonly int[] CoeficientesRucPrivado = [4, 3, 2, 7, 6, 5, 4, 3, 2];
    private static readonly int[] CoeficientesRucPublico = [3, 2, 7, 6, 5, 4, 3, 2];

    public static bool EsValida(string? identificacion)
    {
        if (string.IsNullOrWhiteSpace(identificacion))
        {
            return false;
        }

        ReadOnlySpan<char> valor = identificacion.AsSpan().Trim();
        return valor.Length switch
        {
            10 => EsCedulaValida(valor),
            13 => EsRucValido(valor),
            _ => false
        };
    }

    public static bool EsCedulaValida(string? cedula)
    {
        if (string.IsNullOrWhiteSpace(cedula))
        {
            return false;
        }

        return EsCedulaValida(cedula.AsSpan().Trim());
    }

    public static bool EsRucValido(string? ruc)
    {
        if (string.IsNullOrWhiteSpace(ruc))
        {
            return false;
        }

        return EsRucValido(ruc.AsSpan().Trim());
    }

    private static bool EsCedulaValida(ReadOnlySpan<char> cedula)
    {
        if (cedula.Length != 10 || !ContieneSoloDigitosAscii(cedula))
        {
            return false;
        }

        int provincia = ObtenerCodigoProvincia(cedula);
        if (!EsProvinciaValida(provincia))
        {
            return false;
        }

        int tercerDigito = cedula[2] - '0';
        if (tercerDigito > 5)
        {
            return false;
        }

        return ValidarModulo10(cedula);
    }

    private static bool EsRucValido(ReadOnlySpan<char> ruc)
    {
        if (ruc.Length != 13 || !ContieneSoloDigitosAscii(ruc))
        {
            return false;
        }

        if (!ruc.EndsWith("001", StringComparison.Ordinal))
        {
            return false;
        }

        int provincia = ObtenerCodigoProvincia(ruc);
        if (!EsProvinciaValida(provincia))
        {
            return false;
        }

        int tercerDigito = ruc[2] - '0';
        return tercerDigito switch
        {
            >= 0 and <= 5 => EsCedulaValida(ruc[..10]),
            9 => ValidarModulo11(ruc[..9], CoeficientesRucPrivado, ruc[9] - '0'),
            6 => ruc[9..].SequenceEqual("0001") &&
                 ValidarModulo11(ruc[..8], CoeficientesRucPublico, ruc[8] - '0'),
            _ => false
        };
    }

    private static bool ContieneSoloDigitosAscii(ReadOnlySpan<char> texto)
    {
        foreach (char c in texto)
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }
        }

        return true;
    }

    private static int ObtenerCodigoProvincia(ReadOnlySpan<char> identificacion)
    {
        return ((identificacion[0] - '0') * 10) + (identificacion[1] - '0');
    }

    private static bool EsProvinciaValida(int provincia)
    {
        return (provincia >= 1 && provincia <= 24) || provincia == 30;
    }

    private static bool ValidarModulo10(ReadOnlySpan<char> cedula)
    {
        int suma = 0;
        for (int i = 0; i < CoeficientesModulo10.Length; i++)
        {
            int producto = (cedula[i] - '0') * CoeficientesModulo10[i];
            if (producto >= 10)
            {
                producto -= 9;
            }

            suma += producto;
        }

        int verificadorEsperado = (10 - (suma % 10)) % 10;
        int verificadorActual = cedula[9] - '0';
        return verificadorEsperado == verificadorActual;
    }

    private static bool ValidarModulo11(
        ReadOnlySpan<char> digitos,
        int[] coeficientes,
        int verificadorActual)
    {
        int suma = 0;
        for (int i = 0; i < coeficientes.Length; i++)
        {
            suma += (digitos[i] - '0') * coeficientes[i];
        }

        int residuo = suma % 11;
        // Cuando residuo es 1, el esperado seria 10 (no representable en un solo digito) -> invalido.
        int verificadorEsperado = residuo == 0 ? 0 : 11 - residuo;
        return verificadorEsperado == verificadorActual;
    }
}
