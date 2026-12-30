using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Domain.Validacion.Reglas;

public sealed class ReglaFechaValor : IReglaValidacionOrden
{
    public IEnumerable<MotivoRechazo> Validar(ContextoValidacionOrden contexto)
    {
        if (!ParserFechaValor.IntentarParsear(contexto.Orden.FechaValorRaw, out DateOnly fechaValor))
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.FechaValorInvalida,
                $"La fecha_valor debe tener el formato válido {ParserFechaValor.FormatoFecha}.");
            yield break;
        }

        if (fechaValor < contexto.FechaProceso)
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.FechaValorAnterior,
                $"La fecha_valor ({fechaValor:yyyy-MM-dd}) no puede ser anterior a la fecha de proceso ({contexto.FechaProceso:yyyy-MM-dd}).");
        }
        else
        {
            DateOnly fechaMaxima = contexto.FechaProceso.AddDays(contexto.Opciones.DiasMaximosFechaValor);
            if (fechaValor > fechaMaxima)
            {
                yield return new MotivoRechazo(
                    CodigosErrorValidacion.FechaValorPosterior,
                    $"La fecha_valor ({fechaValor:yyyy-MM-dd}) no puede ser posterior a {contexto.Opciones.DiasMaximosFechaValor} días calendario desde la fecha de proceso ({fechaMaxima:yyyy-MM-dd}).");
            }
        }
    }
}
