using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectPartnerCataloguesCommand"/> (FR-601, FR-607, FR-101, NFR-02, NFR-07, Q4): writes, for each
/// company the platform declares, its document (<see cref="PartnerView"/>): the APIs of the internal view the last pass kept
/// that the journal of the openings opens to it (<see cref="PartnerCatalogue.Project"/>), each dated by that pass, but never
/// an API private to its owner team (A5.2), which exists for no one else; and the open part of each of them, the operations
/// the pass kept of its contract and its verified examples (<see cref="PartnerExamples.VerifiedIn"/>), nothing of a team, and
/// nothing of what the owner team masked from the partners (FR-602, <see cref="MaskedDescription"/>): it is left out here,
/// where the document is written, never where it is read. So are the breaking changes of the open part whose migration guide
/// the owner team published (FR-609, <see cref="OpenApi"/>), from which the notices of the portal are read: a company is
/// told by its own document, or not at all, and the texts of a guide are judged for each company, by what it may read. An API
/// that no team owns (A4.2), or that is deleted from the catalogue (A2.9), is written whole and left out where the document is read, so that an
/// owner, or a restoration, gives it back at once; the texts of the others may not name it meanwhile.
/// An empty view before the first pass. A document per company, never the internal view filtered at the reading. Run at an
/// interval of at most five minutes, so that a decision reaches the « Portail partenaires » within five minutes (Q4). One at
/// a time in the process, from what it reads to what it writes: the views a pass wrote from what was decided before a
/// masking never replace those written after it.
/// </summary>
public sealed class ProjectPartnerCataloguesUseCase(
    IKeptCatalogueGateway catalogue,
    IPartnerContentSources sources,
    IKeptPartnerDecisionsGateway journal,
    IPartnerCompaniesGateway companies,
    IPartnerCatalogueStoreGateway store)
{
    private readonly OneAtATime one = new();

    public Task HandleAsync(ProjectPartnerCataloguesCommand command, CancellationToken cancellationToken) => one.RunAsync(ProjectAsync, cancellationToken);

    private async Task ProjectAsync(CancellationToken cancellationToken)
    {
        var declared = await companies.ReadAsync(cancellationToken);
        // A partner belongs to no team: an API private to its owner team (A5.2) exists for no partner, opened or not.
        var whole = await catalogue.ReadAsync(cancellationToken);
        var kept = whole?.SeenBy([], await catalogue.PrivateApisAsync(cancellationToken));
        var decisions = await journal.ReadAsync(cancellationToken);
        var views = declared.Select(company => PartnerCatalogue.Project(company.Declared.Id, kept, decisions)).ToList();
        var masks = await journal.ReadMasksAsync(cancellationToken);
        // Read once whatever the number of companies: each API open to one of them, and the names none of them may read.
        List<OpenApi> open = [];
        foreach (var name in views.SelectMany(view => view.Apis).Select(api => api.Name).Distinct())
        {
            open.Add(await OpenApis.ReadAsync(sources, kept!, name, masks.InForce(name), cancellationToken));
        }

        var names = await OpenApis.NamesAsync(sources, whole!, declared, open, cancellationToken);
        var shown = ApisShownOutside.Of(whole).But(await catalogue.DeletedAsync(cancellationToken));
        foreach (var view in views)
        {
            await store.WriteAsync(new PartnerView(view, [.. open.Where(api => view.Find(api.Content.Api) is not null).Select(api => api.ReadBy(view.Showing(shown), names))]), cancellationToken);
        }
    }
}
