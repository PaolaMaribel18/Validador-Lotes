using ValidadorLotes.Domain.Entidades;
using ValidadorLotes.Domain.Identificacion;

namespace ValidadorLotes.Domain.Validacion.Reglas;

public sealed class ReglaIdentificacion : IReglaValidacionOrden
{
    public IEnumerable<MotivoRechazo> Validar(ContextoValidacionOrden contexto)
    {
        if (!ValidadorIdentificacionEcuatoriana.EsValida(contexto.Orden.Identificacion))
        {
            yield return new MotivoRechazo(
                CodigosErrorValidacion.IdentificacionInvalida,
                "La identificación debe ser una cédula ecuatoriana válida (10 dígitos, módulo 10) o un RUC válido (13 dígitos terminado en 001).");
        }
    }
}
