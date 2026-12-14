namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="ProjectApiOperationsUseCase"/> (FR-103, NFR-02, NFR-03, EP-001-S11): the calls Test design counted of
/// each operation and of each field of its request, in the window of traffic that ends at the pass, its duration that of
/// the staleness threshold of the instance. Owned by the catalogue, so that no use case of the catalogue calls the use case
/// of Test design: the adapter asks Test design's published query and brings back names and numbers only.
/// </summary>
public interface IOperationTrafficGateway
{
    /// <summary>The calls counted of each API in the window that ends at <paramref name="pass"/>; an API with no call counted is not listed.</summary>
    IReadOnlyList<ObservedApiTraffic> CountedUntil(DateTimeOffset pass);

    /// <summary>The async twin of <see cref="CountedUntil"/>.</summary>
    ValueTask<IReadOnlyList<ObservedApiTraffic>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken);
}
