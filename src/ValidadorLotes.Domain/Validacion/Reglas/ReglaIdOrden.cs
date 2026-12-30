using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Domain.Validacion.Reglas;

public sealed class ReglaIdOrden : IReglaValidacionOrden
{
    public IEnumerable<MotivoRechazo> Validar(ContextoValidacionOrden contexto)
    {
        if (string.IsNullOrWhiteSpace(contexto.Orden.IdOrden))
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.IdOrdenRequerido,
                "El campo id_orden es obligatorio.");
        }
    }
}
