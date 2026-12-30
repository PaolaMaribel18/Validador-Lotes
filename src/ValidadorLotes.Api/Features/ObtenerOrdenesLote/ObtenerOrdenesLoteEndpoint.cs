using Microsoft.EntityFrameworkCore;
using ValidadorLotes.Api.Common;
using ValidadorLotes.Api.Features.Shared;
using ValidadorLotes.Api.Infrastructure.Persistence;
using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Api.Features.ObtenerOrdenesLote;

public static class ObtenerOrdenesLoteEndpoint
{
    private static readonly HashSet<string> EstadosPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(EstadoOrden.VALIDA),
        nameof(EstadoOrden.RECHAZADA),
        nameof(EstadoOrden.REQUIERE_APROBACION)
    };

    public static RouteHandlerBuilder MapObtenerOrdenesLote(this IEndpointRouteBuilder endpoints)
    {
        return endpoints
            .MapGet("/api/lotes/{idLote}/ordenes", HandleAsync)
            .WithName("ObtenerOrdenesLote")
            .WithTags("Lotes")
            .Produces<OrdenesLoteResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        string idLote,
        string? estado,
        HttpContext httpContext,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        string? filtroNormalizado = null;
        if (!string.IsNullOrWhiteSpace(estado))
        {
            string candidato = estado.Trim();
            if (!EstadosPermitidos.Contains(candidato))
            {
                return ErrorResponses.CrearProblem(
                    httpContext,
                    StatusCodes.Status400BadRequest,
                    "Filtro de estado inválido",
                    $"El estado '{candidato}' no es válido. Valores permitidos: VALIDA, RECHAZADA, REQUIERE_APROBACION.",
                    "ESTADO_INVALIDO");
            }

            filtroNormalizado = candidato.ToUpperInvariant();
        }

        string idNormalizado = idLote.Trim();
        bool existeLote = await db.Lotes
            .AsNoTracking()
            .AnyAsync(l => l.IdLote == idNormalizado, cancellationToken);

        if (!existeLote)
        {
            return ErrorResponses.CrearProblem(
                httpContext,
                StatusCodes.Status404NotFound,
                "Lote no encontrado",
                $"No existe un lote procesado con identificador '{idNormalizado}'.",
                "LOTE_NO_ENCONTRADO");
        }

        IQueryable<OrdenPagoEntity> query = db.OrdenesPago
            .AsNoTracking()
            .Where(o => o.IdLote == idNormalizado);

        if (filtroNormalizado is not null)
        {
            query = query.Where(o => o.Estado == filtroNormalizado);
        }

        List<OrdenPagoEntity> entidades = await query
            .OrderBy(o => o.NumeroLinea)
            .ToListAsync(cancellationToken);

        List<OrdenPagoResponse> ordenes = entidades
            .Select(o => new OrdenPagoResponse(
                NumeroLinea: o.NumeroLinea,
                IdOrden: o.IdOrden,
                CuentaOrigen: o.CuentaOrigen,
                CuentaDestino: o.CuentaDestino,
                BancoDestino: o.BancoDestino,
                MontoRaw: o.MontoRaw,
                Monto: o.Monto,
                Moneda: o.Moneda,
                FechaValorRaw: o.FechaValorRaw,
                FechaValor: o.FechaValor,
                Beneficiario: o.Beneficiario,
                Identificacion: o.Identificacion,
                Estado: o.Estado,
                MotivosRechazo: ResumenLoteMapper.DeserializarMotivos(o.MotivosRechazoJson)))
            .ToList();

        return Results.Ok(new OrdenesLoteResponse(
            IdLote: idNormalizado,
            FiltroEstado: filtroNormalizado,
            TotalOrdenes: ordenes.Count,
            Ordenes: ordenes));
    }
}
