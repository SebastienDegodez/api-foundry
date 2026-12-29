using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The partner companies of the platform, first-class collection (FR-601, FR-603), by name: those its settings seed and those
/// an administrator declared, as the decisions of the journal left them. One company per name, one per address of a portal,
/// current or former, and one per issuer: an issuer ties an identity to one company alone.
/// </summary>
public sealed class PartnerCompanies : IEnumerable<PartnerDeclaration>
{
    private readonly IReadOnlyList<PartnerDeclaration> declarations;

    private PartnerCompanies(IEnumerable<PartnerDeclaration> declarations, PartnerCompanyDecisions journal)
    {
        this.declarations = [.. declarations.OrderBy(declaration => declaration.Declared.Company.Name, StringComparer.OrdinalIgnoreCase)];
        Journal = journal;
    }

    /// <summary>No partner company.</summary>
    public static PartnerCompanies None { get; } = new([], PartnerCompanyDecisions.None);

    /// <summary>Every decision that made these companies what they are, those about the companies withdrawn since included.</summary>
    public PartnerCompanyDecisions Journal { get; }

    public static PartnerCompanies Of(IEnumerable<PartnerDeclaration> declarations) => new(declarations, PartnerCompanyDecisions.None);

    /// <summary>This very company, in the same partnership; none when the platform does not know it, or no more.</summary>
    public PartnerDeclaration? Find(PartnerCompanyId company) => declarations.FirstOrDefault(declaration => declaration.Declared.Id == company);

    /// <summary>The company that has this slug now, whatever its partnership; none when no company has it, nor for a text that is no slug.</summary>
    public PartnerDeclaration? WithSlugOf(string? slug) => declarations.FirstOrDefault(declaration => declaration.Declared.Id.Value == slug);

    /// <summary>The company whose people this issuer federates; none for any other issuer.</summary>
    public PartnerDeclaration? FederatedBy(PartnerIssuer issuer) => declarations.FirstOrDefault(declaration => declaration.Declared.Issuer == issuer);

    /// <summary>
    /// The company whose portal answers at this address, or did: a former address leads to its company. One the settings seed
    /// first, whose address may have been given to another company before the setting was; none for any other text.
    /// </summary>
    public PartnerDeclaration? At(string? address) =>
        PortalAddress.Read(address) is { } read
            ? declarations.Where(declaration => declaration.Declared.Portal.Addresses.Contains(read)).MaxBy(declaration => declaration.IsSeeded)
            : null;

    /// <summary>
    /// The address the portal of this company answers at now: the first of its own no company seeded since has taken; the present
    /// one all the same when others have them all, so that a company can always be shown, and withdrawn.
    /// </summary>
    public PortalAddress AddressOf(FederatedCompany company) =>
        company.Portal.Addresses.FirstOrDefault(address => At(address.Value)?.Declared.Id == company.Id) ?? company.Portal.Addresses.Current;

    /// <summary>The names and the addresses this company has, and had.</summary>
    internal IEnumerable<string> NamesOf(PartnerCompanyId company) => NamesWhere(known => known.Value == company.Value);

    /// <summary>The names and the addresses the other companies have, and had, those withdrawn since included.</summary>
    internal IEnumerable<string> NamesOfOthersThan(PartnerCompanyId company) => NamesWhere(known => known.Value != company.Value);

    /// <summary>The names and the addresses the companies have, and had, those withdrawn since included.</summary>
    internal IEnumerable<string> Names() => NamesWhere(_ => true);

    private IEnumerable<string> NamesWhere(Func<PartnerCompanyId, bool> isOne) =>
        declarations.Select(declaration => declaration.Declared).Concat(Journal.SelectMany(decision => decision.Change.States()))
            .Where(known => isOne(known.Id)).SelectMany(known => known.Portal.Names());

    /// <summary>
    /// The name of a company (« Lumen Bank »), the last one it had when it was withdrawn or closed since; its slug for a company the
    /// platform never knew.
    /// </summary>
    public string NameOf(PartnerCompanyId company) =>
        (Find(company)?.Declared ?? Journal.LastAbout(company)?.Change.Latest)?.Company.Name ?? company.Value;

    /// <summary>
    /// The instant the issuer of this company began to federate it, when it had another one before, or had been withdrawn: no
    /// session nor token of before is of it, so that an issuer put back gives none back. None for the first declaration under a
    /// slug whose issuer never changed: its people may have been signed in before it was told.
    /// </summary>
    public DateTimeOffset? BeginningOf(PartnerCompanyId company) => Find(company) switch
    {
        null => null,
        { IsSeeded: true } => Journal.LastWithdrawalOf(company)?.By.Trace.At,
        _ => Journal.LastFederationOf(company)?.By.Trace.At,
    };

    /// <summary>
    /// The company an administrator changes or withdraws: one declared here (<see cref="DeclaredHere"/>), and no decision was made about since
    /// they read it, else <see cref="PartnerCompanyChangedException"/>.
    /// </summary>
    public FederatedCompany Decidable(PartnerCompanyRead read)
    {
        var company = DeclaredHere(read.Company);
        return Journal.LastAbout(company.Id)?.By.Id.Text == read.Revision ? company : throw new PartnerCompanyChangedException(company.Company.Name);
    }

    /// <summary>
    /// The company of this slug an administrator declared, which alone is changed, withdrawn and exported: one the platform knows,
    /// else <see cref="PartnerCompanyUnknownException"/>; and none the settings seed, else <see cref="PartnerCompanySeededException"/>:
    /// they are the file of those.
    /// </summary>
    public FederatedCompany DeclaredHere(string slug) => WithSlugOf(slug) switch
    {
        null => throw new PartnerCompanyUnknownException(slug),
        { IsSeeded: true, Declared: var seeded } => throw new PartnerCompanySeededException(seeded.Company.Name),
        { Declared: var company } => company,
    };

    /// <summary>
    /// Whether the API of this entry awaits the confirmation of its owner team before it opens to this company (FR-601): the
    /// import the present partnership was declared by proposes it to this team, which decided nothing about it since.
    /// </summary>
    public bool Awaits(PartnerCompanyId company, CatalogueEntry entry, PartnerDecisions decided) =>
        Find(company) is { IsSeeded: false } && Journal.ProposedTo(company).Hold(entry) && !decided.Concern(new PartnerOpening(entry.Name(), company));

    /// <summary>
    /// Whether this answer to the opening an import proposed is new: not when the last decision is already this very one; refused
    /// with <see cref="PartnerOpeningNotAwaitedException"/> when the API of this entry does not await it, or no more.
    /// </summary>
    public bool AdmitsAnswer(PartnerMove answer, CatalogueEntry entry, PartnerDecisions decided)
    {
        if (decided.EndWith(answer))
        {
            return false;
        }

        var (api, company) = answer.Opening;
        return Awaits(company, entry, decided) ? true : throw new PartnerOpeningNotAwaitedException(api, NameOf(company));
    }

    /// <summary>
    /// Admits what this change makes of a company, beside the others: refused with
    /// <see cref="PartnerCompanyChangedException"/> when the company is not what the change was decided on,
    /// <see cref="PartnerCompanyAlreadyDeclaredException"/> when another one has its name, seeded or declared,
    /// <see cref="PartnerPortalAddressTakenException"/> when another one has or had one of the addresses it takes, and
    /// <see cref="PartnerIssuerTakenException"/> when its issuer federates another one.
    /// </summary>
    public void Admit(PartnerCompanyChange change)
    {
        if (change.From is { } decidedOn && Find(decidedOn.Id)?.Declared != decidedOn)
        {
            throw new PartnerCompanyChangedException(NameOf(decidedOn.Id));
        }

        if (change.To is { } company)
        {
            Admit(change, company, [.. declarations.Select(other => other.Declared).Where(other => change.Declares || other.Id != company.Id)]);
        }
    }

    /// <summary>These companies once this decision is made.</summary>
    public PartnerCompanies Once(PartnerCompanyDecision decision)
    {
        var change = decision.Change;
        var trace = change.Declares ? decision.By.Trace : Find(change.Id)?.Trace;
        var others = declarations.Where(declaration => declaration.Declared.Id != change.Id);
        return new PartnerCompanies(change.To is { } company ? [.. others, new PartnerDeclaration(company, trace)] : others, Journal.Then(decision));
    }

    /// <summary>
    /// These companies, the one of this slug closed by a decision about it that cannot be applied, which this identifies: an
    /// access that cannot be told is no access. Declared again, it is another partnership, as after a withdrawal.
    /// </summary>
    public PartnerCompanies Closed(PartnerCompanyId company, Guid end) =>
        new(declarations.Where(declaration => declaration.Declared.Id.Value != company.Value), Journal.Closing(company, end));

    /// <summary>
    /// These companies beside those the settings seed: a company seeded wins over one declared under the same slug or by the
    /// same issuer before the setting was, which is not read as long as the setting is there. One seeded under a slug that was
    /// withdrawn starts from nothing, as one declared again.
    /// </summary>
    public PartnerCompanies Beside(IReadOnlyCollection<PartnerDeclaration> seeded) => new(
        [
            .. seeded.Select(company => company with { Declared = company.Declared.Beginning(Journal) }),
            .. declarations.Where(kept => seeded.All(company => company.Declared.Id.Value != kept.Declared.Id.Value && company.Declared.Issuer != kept.Declared.Issuer)),
        ],
        Journal);

    public IEnumerator<PartnerDeclaration> GetEnumerator() => declarations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>What the change gives the company, and that alone, is new among the others: what it had already stays its own.</summary>
    private static void Admit(PartnerCompanyChange change, FederatedCompany company, IReadOnlyCollection<FederatedCompany> others)
    {
        if (change.Names && others.FirstOrDefault(other => other.Portal.IsNamedAs(company.Portal)) is { } namesake)
        {
            throw new PartnerCompanyAlreadyDeclaredException(namesake.Company.Name);
        }

        if (others.FirstOrDefault(other => other.Portal.Addresses.Intersect(change.TakenAddresses).Any()) is { } neighbour)
        {
            throw new PartnerPortalAddressTakenException(neighbour.Company.Name);
        }

        if (change.Federates && others.FirstOrDefault(other => other.Issuer == company.Issuer) is { } holder)
        {
            throw new PartnerIssuerTakenException(holder.Company.Name);
        }
    }
}
