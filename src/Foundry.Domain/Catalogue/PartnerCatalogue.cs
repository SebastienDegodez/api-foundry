using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The view of the catalogue of one partner company, the document <c>partenaire:&lt;company&gt;</c> the projection writes
/// (FR-601, FR-101, NFR-07): the APIs open to the company alone, each with its version and the date of the pass that
/// verified it, by name. Written from the internal view and the journal of the openings, never an internal view filtered at
/// the reading: an API not open to the company is not in it at all.
/// </summary>
public sealed class PartnerCatalogue
{
    private readonly IReadOnlyList<PartnerApi> apis;

    private PartnerCatalogue(PartnerCompanyId company, IEnumerable<PartnerApi> apis)
    {
        Company = company;
        this.apis = [.. apis.OrderBy(api => api.Name.Value, StringComparer.OrdinalIgnoreCase).ThenBy(api => api.Name.Value, StringComparer.Ordinal)];
    }

    /// <summary>The company this view is for.</summary>
    public PartnerCompanyId Company { get; }

    /// <summary>The APIs open to the company, by name.</summary>
    public IReadOnlyList<PartnerApi> Apis => apis;

    /// <summary>This view as it was kept.</summary>
    public static PartnerCatalogue Of(PartnerCompanyId company, IEnumerable<PartnerApi> apis) => new(company, apis);

    /// <summary>
    /// The view of <paramref name="company"/> after this pass: each API of the internal view with a contract that the journal
    /// opens to the company, dated by the pass that verified it; none before the first pass, and an API without contract,
    /// deduced from traffic, never.
    /// </summary>
    public static PartnerCatalogue Project(PartnerCompanyId company, InternalCatalogue? catalogue, PartnerDecisions decisions)
    {
        var open = decisions.OpenTo(company);
        var entries = catalogue?.Entries ?? CatalogueEntries.None;
        var verifiedAt = catalogue?.ProjectedAt ?? DateTimeOffset.MinValue;
        return new(company, entries.Where(entry => entry.Proposal is null && open.Contains(entry.Name()))
            .Select(entry => new PartnerApi(entry.Api.Identity, verifiedAt)));
    }

    /// <summary>The API of this name, when it is open to the company; none otherwise, as for a name that exists nowhere.</summary>
    public PartnerApi? Find(ApiName name) => apis.FirstOrDefault(api => api.Name == name);

    /// <summary>The APIs whose name the words typed find, each word starting a word of the name (FR-106); none for blank words.</summary>
    public IReadOnlyList<PartnerApi> Found(SearchWords typed) =>
        typed.IsBlank() ? [] : [.. apis.Where(api => Finds(typed, SearchWords.Of(api.Name.Value)))];

    private static bool Finds(SearchWords typed, SearchWords name) =>
        typed.Words.All(word => name.Words.Any(part => part.StartsWith(word, StringComparison.Ordinal)));
}
