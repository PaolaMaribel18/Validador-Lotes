namespace ValidadorLotes.Api.Infrastructure.Persistence;

public sealed class OrdenPagoEntity
{
    public long Id { get; set; }
    public string IdLote { get; set; } = string.Empty;
    public int NumeroLinea { get; set; }
    public string IdOrden { get; set; } = string.Empty;
    public string CuentaOrigen { get; set; } = string.Empty;
    public string CuentaDestino { get; set; } = string.Empty;
    public string BancoDestino { get; set; } = string.Empty;
    public string MontoRaw { get; set; } = string.Empty;
    public decimal? Monto { get; set; }
    public string Moneda { get; set; } = string.Empty;
    public string FechaValorRaw { get; set; } = string.Empty;
    public DateOnly? FechaValor { get; set; }
    public string Beneficiario { get; set; } = string.Empty;
    public string Identificacion { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string MotivosRechazoJson { get; set; } = "[]";

    public LoteEntity? Lote { get; set; }
}
