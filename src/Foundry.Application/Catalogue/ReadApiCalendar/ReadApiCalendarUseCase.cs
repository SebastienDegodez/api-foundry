using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Handles <see cref="ReadApiCalendarQuery"/> (FR-305, NFR-03).</summary>
public sealed class ReadApiCalendarUseCase(IKeptCatalogueGateway catalogue, IKeptServiceEndsGateway journal, StalenessThreshold threshold, TimeProvider clock)
{
    public Task<ApiCalendarViewModel> HandleAsync(ReadApiCalendarQuery query, CancellationToken cancellationToken)
    {
        _ = (catalogue, journal, threshold, clock, query, cancellationToken);
        return Task.FromResult(new ApiCalendarViewModel(null, null, null));
    }
}
