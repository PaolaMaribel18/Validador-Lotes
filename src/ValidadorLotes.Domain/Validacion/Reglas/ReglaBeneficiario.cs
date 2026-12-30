using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Domain.Validacion.Reglas;

public sealed class ReglaBeneficiario : IReglaValidacionOrden
{
    public IEnumerable<MotivoRechazo> Validar(ContextoValidacionOrden contexto)
    {
        string beneficiario = contexto.Orden.Beneficiario?.Trim() ?? string.Empty;

        if (beneficiario.Length == 0)
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.BeneficiarioRequerido,
                "El campo beneficiario es obligatorio.");
        }
        else if (beneficiario.Length > contexto.Opciones.LongitudMaximaBeneficiario)
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.BeneficiarioExcedeLongitud,
                $"El beneficiario no puede superar los {contexto.Opciones.LongitudMaximaBeneficiario} caracteres.");
        }
    }
}
