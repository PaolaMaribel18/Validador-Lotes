using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Domain.Validacion;

public sealed record ContextoValidacionOrden(
    OrdenEntrada Orden,
    DateOnly FechaProceso,
    OpcionesValidacion Opciones);

public interface IReglaValidacionOrden
{
    IEnumerable<MotivoRechazo> Validar(ContextoValidacionOrden contexto);
}
