using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectPublicCatalogueCommand"/> (A5.2, AC-02, AC-06): writes the « public » view from the internal view
/// the last pass kept: each API whose visibility in force is public, with its name, its version, its protocol and the
/// operations the pass kept of it, dated by that pass; an internal or private API is never written there. Nothing of a
/// team is copied: no owner, no traffic, no divergence, no audit, no example. Before the first pass, the view is empty.
/// Run at the end of each pass, with the views of the partner companies, and after each decision on a visibility, so that a
/// decision is read without signing in at once, not at the next pass. What the owner team masked from the partners (FR-602)
/// is left out of it too: a partner reads this view as anyone does, by signing out. So is each text of the contract that names the
/// inside (<see cref="ContractTexts"/>, FR-607): a team, a service, a repository, an API that is not public or a partner company; all of
/// them when these names cannot be read. One at a time in the process, from what it reads to what it writes, as the views of the
/// partner companies.
/// </summary>
public sealed class ProjectPublicCatalogueUseCase(
    IKeptCatalogueGateway catalogue, IPublicContentSources sources, IKeptVisibilitiesGateway visibilities, IKeptPartnerDecisionsGateway decisions,
    IPublicCatalogueStoreGateway store)
{
    private readonly OneAtATime one = new();

    public Task HandleAsync(ProjectPublicCatalogueCommand command, CancellationToken cancellationToken) => one.RunAsync(ProjectAsync, cancellationToken);

    private async Task ProjectAsync(CancellationToken cancellationToken)
    {
        var kept = await catalogue.ReadAsync(cancellationToken);
        var masks = await decisions.ReadMasksAsync(cancellationToken);
        List<PublicApiView> published = [];
        foreach (var entry in kept?.Entries ?? CatalogueEntries.None)
        {
            var identity = entry.Api.Identity;
            if ((await visibilities.ReadAsync(identity.Name, cancellationToken)).Current == ApiVisibility.Public)
            {
                var masked = await MaskedDescriptions.ReadRequestsAsync(sources, entry, masks.InForce(identity.Name), cancellationToken);
                published.Add(new PublicApiView(identity.Name.Value, identity.Version.Value, entry.Api.Protocol.Name, masked is null ? null : masked.Shown() with { Answers = [] }));
            }
        }

        var names = await NamesAsync(kept, published, cancellationToken);
        var shown = ApisShownOutside.Of(kept).But(await catalogue.DeletedAsync(cancellationToken));
        List<string> read = [.. published.Select(api => api.Name).Where(name => shown.Hold(new ApiName(name)))];
        List<PublicApiView> readable = [.. published.Select(api => api with { Operations = api.Operations?.Without(KeptFromAnyone(api, names, read).ToldBy) })];
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await store.WriteAsync(kept is null ? PublicCatalogueView.Empty : new PublicCatalogueView(kept.ProjectedAt, readable), budget.Token);
    }

    /// <summary>The names nobody outside may read, read once for all these APIs, and not at all while none of them writes a text; none when a source of names cannot be read.</summary>
    private async Task<KnownNames?> NamesAsync(InternalCatalogue? whole, IReadOnlyList<PublicApiView> published, CancellationToken cancellationToken) =>
        published.Any(api => api.Operations is { } contract && ContractTexts.Of(contract).Any())
            ? await OpenApis.EveryNameAsync(sources, whole!, await sources.CompaniesAsync(cancellationToken), cancellationToken)
            : null;

    /// <summary>What no text of this API may name: these names, but those of the public APIs (<paramref name="read"/>) and those it bears itself.</summary>
    private static InternalNames KeptFromAnyone(PublicApiView api, KnownNames? names, IReadOnlyList<string> read) =>
        names?.KeptFromAnyone([.. read, api.Name, .. ContractTexts.NamesIn(api.Operations!)]) ?? InternalNames.Unreadable;
}
