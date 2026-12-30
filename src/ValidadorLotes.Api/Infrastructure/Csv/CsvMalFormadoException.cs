namespace ValidadorLotes.Api.Infrastructure.Csv;

public sealed class CsvMalFormadoException : Exception
{
    public CsvMalFormadoException(string message)
        : base(message)
    {
    }

    public CsvMalFormadoException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
