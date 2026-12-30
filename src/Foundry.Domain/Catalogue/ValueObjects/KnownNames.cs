using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The names Foundry knows that a text for a partner may not hold (FR-607, NFR-07): the teams, the services, the repositories
/// and the APIs, whatever the visibility of an API, and the partner companies. Which of them a company may read is its own: its
/// name and the APIs open to it. The names inside the company are held by their letters, the same for every company, prepared once.
/// </summary>
public sealed record KnownNames(ValueList<string> InternalLetters, PartnerCompanies Companies)
{
    /// <summary>The names of the whole catalogue, private APIs included, these the teams declare or the traffic shows, and these companies.</summary>
    public static KnownNames Of(InternalCatalogue whole, IEnumerable<string> declared, PartnerCompanies companies) =>
        new([.. InternalNames.LettersOf([.. whole.Names(), .. declared])], companies);

    /// <summary>Those the company of this view may not read, beside what it reads in the open part of an API.</summary>
    public InternalNames KeptFrom(PartnerCatalogue view, IEnumerable<string> shown) => InternalNames.OfLetters(
        [.. InternalLetters, .. InternalNames.LettersOf(Companies.NamesOfOthersThan(view.Company))],
        [.. ReadBy(view), .. shown]);

    /// <summary>Those nobody who did not sign in may read, the companies included, beside these names they read: those of the public APIs, and what they read of one of them.</summary>
    public InternalNames KeptFromAnyone(IEnumerable<string> shown) => InternalNames.OfLetters([.. InternalLetters, .. InternalNames.LettersOf(Companies.Names())], shown);

    /// <summary>The names the company of this view reads: its own, and those of the APIs open to it.</summary>
    public IEnumerable<string> ReadBy(PartnerCatalogue view) => Companies.NamesOf(view.Company).Concat(view.Apis.Select(api => api.Name.Value));
}
