using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.MigrationGuides;

/// <summary>
/// The requests of the reviewed examples the last pass kept beside the operations of an API, in their order, and the
/// parameters of the paths of these operations as the contract types them; no operation is described until one is typed.
/// </summary>
internal sealed class KeptRequests : IKeptApiOperationsGateway
{
    private readonly List<ImportedExampleRequest> kept = [];
    private readonly List<CatalogueOperation> described = [];

    public void Keep(ImportedExampleRequest request) => kept.Add(request);

    public void KeepFirst(ImportedExampleRequest request) => kept.Insert(0, request);

    /// <summary>The contract types this parameter of this operation: its place, its type and its format.</summary>
    public void Type(string operation, string parameter, string? kind, string? format, string place = "path", bool combined = false) =>
        described.Add(new CatalogueOperation(operation, null, null,
            [new CatalogueField(parameter, place, new CatalogueFieldType(kind, null, format, null), true, new CatalogueFieldRules([], null, null, null, null, null, null, null))])
        {
            CombinedParameters = combined ? [parameter] : null,
        });

    /// <summary>The request of this example goes to this path.</summary>
    public void Move(string example, string path)
    {
        var rank = kept.FindIndex(request => request.Example == example);
        kept[rank] = kept[rank] with { Path = path };
    }

    /// <summary>The body of the request of this example holds this text in place of that one.</summary>
    public void Write(string example, string text, string replacement)
    {
        var rank = kept.FindIndex(request => request.Example == example);
        kept[rank] = kept[rank] with { Body = kept[rank].Body.Replace(text, replacement, StringComparison.Ordinal) };
    }

    public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult(described.Count == 0 ? null : new CatalogueOperationDescription([.. described]));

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
