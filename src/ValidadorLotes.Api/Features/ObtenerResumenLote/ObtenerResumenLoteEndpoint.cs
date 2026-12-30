using Microsoft.EntityFrameworkCore;
using ValidadorLotes.Api.Common;
using ValidadorLotes.Api.Features.Shared;
using ValidadorLotes.Api.Infrastructure.Persistence;

namespace ValidadorLotes.Api.Features.ObtenerResumenLote;

public static class ObtenerResumenLoteEndpoint
{
    public static RouteHandlerBuilder MapObtenerResumenLote(this IEndpointRouteBuilder endpoints)
    {
        return endpoints
            .MapGet("/api/lotes/{idLote}", HandleAsync)
            .WithName("ObtenerResumenLote")
            .WithTags("Lotes")
            .Produces<ResumenLoteResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        string idLote,
        HttpContext httpContext,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        string idNormalizado = idLote.Trim();
        LoteEntity? lote = await db.Lotes
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.IdLote == idNormalizado, cancellationToken);

        if (lote is null)
        {
            return ErrorResponses.CrearProblem(
                httpContext,
                StatusCodes.Status404NotFound,
                "Lote no encontrado",
                $"No existe un lote procesado con identificador '{idNormalizado}'.",
                "LOTE_NO_ENCONTRADO");
        }

        ResumenLoteResponse resumen =
            await ResumenLoteMapper.DesdePersistenciaAsync(db, lote, yaExistia: true, cancellationToken);
        return Results.Ok(resumen);
    }
}
