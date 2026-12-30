namespace ValidadorLotes.Domain.Entidades;

public sealed record OrdenEntrada(
    int NumeroLinea,
    string IdOrden,
    string CuentaOrigen,
    string CuentaDestino,
    string BancoDestino,
    string MontoRaw,
    string Moneda,
    string FechaValorRaw,
    string Beneficiario,
    string Identificacion);

public sealed record MotivoRechazo(string Codigo, string Mensaje);

public sealed record OrdenEvaluada(
    int NumeroLinea,
    string IdOrden,
    string CuentaOrigen,
    string CuentaDestino,
    string BancoDestino,
    string MontoRaw,
    decimal? Monto,
    string Moneda,
    string FechaValorRaw,
    DateOnly? FechaValor,
    string Beneficiario,
    string Identificacion,
    EstadoOrden Estado,
    IReadOnlyList<MotivoRechazo> MotivosRechazo);

public sealed record MontoPorBanco(
    string BancoDestino,
    int CantidadOrdenes,
    decimal MontoTotal);

public sealed record ResumenLote(
    string IdLote,
    DateOnly FechaProceso,
    DateTimeOffset ProcesadoEnUtc,
    bool YaExistia,
    int TotalOrdenes,
    int CantidadValidas,
    int CantidadRechazadas,
    int CantidadRequiereAprobacion,
    decimal MontoTotalValido,
    decimal MontoTotalRequiereAprobacion,
    IReadOnlyList<MontoPorBanco> MontoValidoPorBanco);

public sealed record ResultadoValidacionLote(
    ResumenLote Resumen,
    IReadOnlyList<OrdenEvaluada> Ordenes);
