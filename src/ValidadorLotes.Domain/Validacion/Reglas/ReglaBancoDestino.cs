using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Domain.Validacion.Reglas;

public sealed class ReglaBancoDestino : IReglaValidacionOrden
{
    public IEnumerable<MotivoRechazo> Validar(ContextoValidacionOrden contexto)
    {
        int longitud = contexto.Opciones.LongitudBancoDestino;
        string banco = contexto.Orden.BancoDestino?.Trim() ?? string.Empty;

        if (banco.Length != longitud || !banco.All(char.IsAsciiLetterOrDigit))
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.BancoDestinoInvalido,
                $"El banco_destino debe tener exactamente {longitud} caracteres alfanuméricos ASCII.");
        }
    }
}
