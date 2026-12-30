using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Domain.Validacion.Reglas;

public sealed class ReglaMonto : IReglaValidacionOrden
{
    public IEnumerable<MotivoRechazo> Validar(ContextoValidacionOrden contexto)
    {
        ResultadoParseoMonto resultado = ParserMonto.IntentarParsear(contexto.Orden.MontoRaw);

        if (!resultado.EsFormatoValido || resultado.Valor is null)
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.MontoInvalido,
                "El monto debe ser un número decimal válido usando punto como separador decimal (sin comas ni notación científica).");
            yield break;
        }

        if (resultado.Valor.Value <= 0m)
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.MontoNoPositivo,
                "El monto debe ser mayor a cero.");
        }

        if (resultado.CantidadDecimales > contexto.Opciones.MaxDecimalesMonto)
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.MontoExcedeDecimales,
                $"El monto no puede tener más de {contexto.Opciones.MaxDecimalesMonto} decimales.");
        }
    }
}
