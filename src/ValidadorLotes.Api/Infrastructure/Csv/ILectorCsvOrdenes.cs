using ValidadorLotes.Domain.Entidades;

namespace ValidadorLotes.Api.Infrastructure.Csv;

public interface ILectorCsvOrdenes
{
    Task<IReadOnlyList<OrdenEntrada>> LeerAsync(Stream stream, CancellationToken cancellationToken = default);
}
