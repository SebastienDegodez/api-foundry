using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.MigrationGuides;

/// <summary>The requests of the reviewed examples the last pass kept beside the operations of an API, in their order.</summary>
internal sealed class KeptRequests : IKeptApiOperationsGateway
{
    private readonly List<ImportedExampleRequest> kept = [];

    public void Keep(ImportedExampleRequest request) => kept.Add(request);

    public void KeepFirst(ImportedExampleRequest request) => kept.Insert(0, request);

    public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<CatalogueOperationDescription?>(null);

    public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<OperationsTraffic?>(null);

    public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([.. kept]);

    public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);
}

/// <summary>The journal of the reviews of the guides, in memory: appended, a second review of a guide never kept.</summary>
internal sealed class KeptReviews : IMigrationGuideJournalGateway
{
    private readonly Dictionary<ApiName, List<MigrationGuideReview>> kept = [];

    public Task<MigrationGuideReviews> ReadAsync(ApiName api, CancellationToken cancellationToken) =>
        Task.FromResult(MigrationGuideReviews.Of(kept.GetValueOrDefault(api) ?? []));

    public Task RecordAsync(ApiName api, MigrationGuideReview review, CancellationToken cancellationToken)
    {
        var reviews = kept.TryGetValue(api, out var found) ? found : kept[api] = [];
        if (reviews.TrueForAll(other => other.Guide != review.Guide))
        {
            reviews.Add(review);
        }

        return Task.CompletedTask;
    }
}
