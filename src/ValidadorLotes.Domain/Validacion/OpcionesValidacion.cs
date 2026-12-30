namespace ValidadorLotes.Domain.Validacion;

public sealed record OpcionesValidacion
{
    public decimal MontoLimiteAprobacion { get; init; } = 50_000.00m;
    public int MaxDecimalesMonto { get; init; } = 2;
    public int DiasMaximosFechaValor { get; init; } = 30;
    public int LongitudCuenta { get; init; } = 10;
    public int LongitudBancoDestino { get; init; } = 4;
    public int LongitudMaximaBeneficiario { get; init; } = 100;
    public IReadOnlySet<string> MonedasPermitidas { get; init; } =
        new HashSet<string>(StringComparer.Ordinal) { "USD" };
}
