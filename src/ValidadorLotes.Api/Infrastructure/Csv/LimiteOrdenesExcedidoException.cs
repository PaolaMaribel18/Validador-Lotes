namespace ValidadorLotes.Api.Infrastructure.Csv;

public sealed class LimiteOrdenesExcedidoException : Exception
{
    public LimiteOrdenesExcedidoException(int maximoPermitido)
        : base($"El archivo excede el máximo permitido de {maximoPermitido} órdenes por lote.")
    {
        MaximoPermitido = maximoPermitido;
    }

    public int MaximoPermitido { get; }
}
