namespace ValidadorLotes.Api.Common;

public sealed class LimitesSettings
{
    public const string Seccion = "Limites";

    public long TamanoMaximoArchivoBytes { get; set; } = 5 * 1024 * 1024;

    public int MaximoOrdenesPorLote { get; set; } = 10_000;
}
