using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the partner companies in the Administration (FR-603): each one, by name, then every decision made about them,
/// the most recent first, those about the companies withdrawn since included.
/// </summary>
public sealed record PartnerCompaniesViewModel(IReadOnlyList<PartnerCompanyViewModel> Companies, IReadOnlyList<PartnerCompanyDecisionViewModel> Decisions);

/// <summary>
/// One partner company: its slug, its name, the issuer that federates its people, its administrator, and who declared it and
/// when; no administrator, nobody and no date for a company the platform seeds by its settings.
/// </summary>
public sealed record PartnerCompanyViewModel(string Company, string Name, string Issuer, string? Administrator, string? DeclaredBy, DateTimeOffset? DeclaredAt)
{
    /// <summary>The address its portal answers at.</summary>
    public required string Address { get; init; }

    /// <summary>Who changed it last; nobody when it is as it was declared.</summary>
    public string? ChangedBy { get; init; }

    /// <summary>When it was changed last.</summary>
    public DateTimeOffset? ChangedAt { get; init; }

    /// <summary>The last decision made about it, which a change or a withdrawal gives back; none for a company the settings seed, neither changed nor withdrawn here.</summary>
    public string? Revision { get; init; }

    /// <summary>How many APIs its people see on their portal, and lose with it; none when that cannot be told for now.</summary>
    public int? OpenApis { get; init; }

    internal static PartnerCompanyViewModel Of(PartnerCompanies companies, PartnerDeclaration declaration, int? openApis)
    {
        var (company, federation) = declaration.Declared;
        // One seeded over a company declared before under the same slug: what was decided about that one is not about it.
        var last = declaration.IsSeeded ? null : companies.Journal.LastAbout(company.Id);
        var changed = last is { Change.Declares: false } ? last.By.Trace : null;
        return new(company.Id.Value, company.Name, federation.Issuer.Value, federation.Administrator?.Email, declaration.Trace?.By.Name, declaration.Trace?.At)
        {
            Address = companies.AddressOf(declaration.Declared).Value,
            ChangedBy = changed?.By.Name,
            ChangedAt = changed?.At,
            Revision = last?.By.Id.Text,
            OpenApis = openApis,
        };
    }
}

/// <summary>
/// One decision of the journal of the partner companies: who made it, when, about which company, by the name it had then, of
/// which kind (<c>declaration</c>, <c>change</c>, <c>withdrawal</c>) and, for a change, what it was and what it became.
/// </summary>
public sealed record PartnerCompanyDecisionViewModel(string By, DateTimeOffset At, string Company, string Kind, IReadOnlyList<PartnerCompanyChangeViewModel> Changes)
{
    internal static PartnerCompanyDecisionViewModel Of(PartnerCompanyDecision decision)
    {
        var (change, signature) = decision;
        return new(signature.Trace.By.Name, signature.Trace.At, change.Known.Company.Name, KindOf(change), [.. PartnerCompanyChangeViewModel.Of(change)]);
    }

    private static string KindOf(PartnerCompanyChange change) => change switch
    {
        { Declares: true } => "declaration",
        { Withdraws: true } => "withdrawal",
        _ => "change",
    };
}

/// <summary>What a change made of a company: its <c>name</c>, the <c>address</c> of its portal, its <c>issuer</c> or its <c>administrator</c>, before and after.</summary>
public sealed record PartnerCompanyChangeViewModel(string Subject, string? From, string? To)
{
    internal static IEnumerable<PartnerCompanyChangeViewModel> Of(PartnerCompanyChange change) =>
        change is { From: { } from, To: { } to } ? Between(change, from, to) : [];

    private static IEnumerable<PartnerCompanyChangeViewModel> Between(PartnerCompanyChange change, FederatedCompany from, FederatedCompany to)
    {
        if (change.Names)
        {
            yield return new("name", from.Portal.Name, to.Portal.Name);
        }

        if (change.Moves)
        {
            yield return new("address", from.Portal.Addresses.Current.Value, to.Portal.Addresses.Current.Value);
        }

        if (change.Federates)
        {
            yield return new("issuer", from.Issuer.Value, to.Issuer.Value);
        }

        if (change.Entrusts)
        {
            yield return new("administrator", from.Federation.Administrator?.Email, to.Federation.Administrator?.Email);
        }
    }
}
