using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IContractsInForce"/> (EP-007): the catalogue the last pass kept, by the rule of the domain
/// (<c>InternalCatalogue.VersionInForceOf</c>, <c>LastVersionInForceOf</c>), the guides of its comparisons the owner teams published, and the mocks of the
/// Microcks at <c>mocks</c>. No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class ContractsInForce(IKeptCatalogueGateway catalogue, IKeptMigrationGuideReviewsGateway reviews, Uri? mocks) : IContractsInForce
{
    public async Task<ApiVersion?> VersionOfAsync(ApiName api, CancellationToken cancellationToken) =>
        (await CatalogueOwningAsync(api, cancellationToken))?.VersionInForceOf(api);

    public async Task<ApiVersion?> LastVersionOfAsync(ApiName api, CancellationToken cancellationToken) =>
        (await CatalogueOwningAsync(api, cancellationToken))?.LastVersionInForceOf(api);

    public async Task<IReadOnlyList<GuidedChangeViewModel>> GuidedChangesOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        var compared = (await catalogue.ReadAsync(cancellationToken))?.Comparisons.Where(comparison => comparison.Replayed() == api) ?? [];
        var guides = MigrationGuides.ProposedFor(VersionComparisons.Of(compared), ApiExamples.None, []);
        var reviewed = await reviews.ReadAsync(api.Name, cancellationToken);
        return [.. guides.Where(guide => reviewed.PublishedOf(guide.Subject.Id) is not null).Select(guide => ViewOf(guide.Subject.Change.Change))];
    }

    public string? MockOf(ApiIdentity api) => mocks is null ? null : MockAddress.Of(mocks, api).Value;

    /// <summary>The catalogue kept, none when no team owns this API in it (A4.2).</summary>
    private async Task<InternalCatalogue?> CatalogueOwningAsync(ApiName api, CancellationToken cancellationToken) =>
        await catalogue.ReadAsync(cancellationToken) is { } kept && !kept.Entries.Unowned().Contains(api) ? kept : null;

    private static GuidedChangeViewModel ViewOf(NamedChange named)
    {
        var (place, facet) = named.Change.Site;
        return new GuidedChangeViewModel(named.Operation.Key.Value, place.Part.Text, [.. place.Location], facet.Kind.Text, facet.Value.Text, named.Change.Judgement.Sign.Text);
    }
}
