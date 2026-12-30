namespace ValidadorLotes.Api.Infrastructure.Persistence;

public sealed class LoteEntity
{
    public string IdLote { get; set; } = string.Empty;
    public DateOnly FechaProceso { get; set; }
    public DateTimeOffset ProcesadoEnUtc { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string HashArchivoSha256 { get; set; } = string.Empty;
    public int TotalOrdenes { get; set; }
    public int CantidadValidas { get; set; }
    public int CantidadRechazadas { get; set; }
    public int CantidadRequiereAprobacion { get; set; }
    public decimal MontoTotalValido { get; set; }
    public decimal MontoTotalRequiereAprobacion { get; set; }

    public ICollection<OrdenPagoEntity> Ordenes { get; set; } = new List<OrdenPagoEntity>();
}
