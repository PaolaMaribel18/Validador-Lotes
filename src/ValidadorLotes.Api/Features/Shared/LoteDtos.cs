using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ValidadorLotes.Api.Infrastructure.Persistence;
using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Api.Features.Shared;

public sealed record CantidadPorEstadoDto(
    int Valida,
    int Rechazada,
    int RequiereAprobacion);

public sealed record MontoPorBancoDto(
    string BancoDestino,
    int CantidadOrdenes,
    decimal MontoTotal);

public sealed record ResumenLoteResponse(
    string IdLote,
    DateOnly FechaProceso,
    DateTimeOffset ProcesadoEnUtc,
    bool YaExistia,
    int TotalOrdenes,
    CantidadPorEstadoDto CantidadPorEstado,
    decimal MontoTotalValido,
    decimal MontoTotalRequiereAprobacion,
    IReadOnlyList<MontoPorBancoDto> MontoValidoPorBanco);

public sealed record OrdenPagoResponse(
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
    string Estado,
    IReadOnlyList<MotivoRechazo> MotivosRechazo);

public sealed record OrdenesLoteResponse(
    string IdLote,
    string? FiltroEstado,
    int TotalOrdenes,
    IReadOnlyList<OrdenPagoResponse> Ordenes);

public static class ResumenLoteMapper
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static ResumenLoteResponse DesdeDominio(ResumenLote resumen)
    {
        return new ResumenLoteResponse(
            IdLote: resumen.IdLote,
            FechaProceso: resumen.FechaProceso,
            ProcesadoEnUtc: resumen.ProcesadoEnUtc,
            YaExistia: resumen.YaExistia,
            TotalOrdenes: resumen.TotalOrdenes,
            CantidadPorEstado: new CantidadPorEstadoDto(
                Valida: resumen.CantidadValidas,
                Rechazada: resumen.CantidadRechazadas,
                RequiereAprobacion: resumen.CantidadRequiereAprobacion),
            MontoTotalValido: resumen.MontoTotalValido,
            MontoTotalRequiereAprobacion: resumen.MontoTotalRequiereAprobacion,
            MontoValidoPorBanco: resumen.MontoValidoPorBanco
                .Select(b => new MontoPorBancoDto(b.BancoDestino, b.CantidadOrdenes, b.MontoTotal))
                .ToList());
    }

    public static async Task<ResumenLoteResponse> DesdePersistenciaAsync(
        AppDbContext db,
        LoteEntity lote,
        bool yaExistia,
        CancellationToken cancellationToken)
    {
        // Se traen unicamente los campos necesarios de ordenes VALIDA para agrupar
        // y sumar en C# con decimal exacto, evitando SUM() en SQLite.
        string estadoValida = nameof(EstadoOrden.VALIDA);
        var ordenesValidas = await db.OrdenesPago
            .AsNoTracking()
            .Where(o => o.IdLote == lote.IdLote && o.Estado == estadoValida)
            .Select(o => new { o.BancoDestino, o.Monto })
            .ToListAsync(cancellationToken);

        var agrupado = new Dictionary<string, (int Cantidad, decimal Monto)>(StringComparer.Ordinal);
        foreach (var orden in ordenesValidas)
        {
            decimal monto = orden.Monto ?? 0m;
            if (agrupado.TryGetValue(orden.BancoDestino, out var acumulado))
            {
                agrupado[orden.BancoDestino] = (acumulado.Cantidad + 1, acumulado.Monto + monto);
            }
            else
            {
                agrupado[orden.BancoDestino] = (1, monto);
            }
        }

        List<MontoPorBancoDto> porBanco = agrupado
            .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
            .Select(kvp => new MontoPorBancoDto(kvp.Key, kvp.Value.Cantidad, kvp.Value.Monto))
            .ToList();

        return new ResumenLoteResponse(
            IdLote: lote.IdLote,
            FechaProceso: lote.FechaProceso,
            ProcesadoEnUtc: lote.ProcesadoEnUtc,
            YaExistia: yaExistia,
            TotalOrdenes: lote.TotalOrdenes,
            CantidadPorEstado: new CantidadPorEstadoDto(
                Valida: lote.CantidadValidas,
                Rechazada: lote.CantidadRechazadas,
                RequiereAprobacion: lote.CantidadRequiereAprobacion),
            MontoTotalValido: lote.MontoTotalValido,
            MontoTotalRequiereAprobacion: lote.MontoTotalRequiereAprobacion,
            MontoValidoPorBanco: porBanco);
    }

    public static string SerializarMotivos(IReadOnlyList<MotivoRechazo> motivos)
    {
        return JsonSerializer.Serialize(motivos, JsonOptions);
    }

    public static IReadOnlyList<MotivoRechazo> DeserializarMotivos(string? motivosJson)
    {
        if (string.IsNullOrWhiteSpace(motivosJson))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<MotivoRechazo>>(motivosJson, JsonOptions) ?? [];
    }
}
