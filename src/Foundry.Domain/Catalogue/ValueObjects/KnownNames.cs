using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The names Foundry knows that a text for a partner may not hold (FR-607, NFR-07): the teams, the services, the repositories
/// and the APIs, whatever the visibility of an API, and the partner companies. Which of them a company may read is its own: its
/// name and the APIs open to it.
/// </summary>
public sealed record KnownNames(ValueList<string> Internal, PartnerCompanies Companies)
{
    /// <summary>The names of the whole catalogue, private APIs included, these the teams declare or the traffic shows, and these companies.</summary>
    public static KnownNames Of(InternalCatalogue whole, IEnumerable<string> declared, PartnerCompanies companies) => new([.. whole.Names(), .. declared], companies);

    /// <summary>Those the company of this view may not read, beside what it reads in the open part of an API.</summary>
    public InternalNames KeptFrom(PartnerCatalogue view, IEnumerable<string> shown) => InternalNames.Of(
        [.. Internal, .. Companies.NamesOfOthersThan(view.Company)],
        [.. Companies.NamesOf(view.Company), .. view.Apis.Select(api => api.Name.Value), .. shown]);
}
