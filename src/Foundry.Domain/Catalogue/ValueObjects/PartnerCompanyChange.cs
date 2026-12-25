using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a decision makes of a partner company (FR-603): from what it was, none when it is declared, to what it is, none when it
/// is withdrawn.
/// </summary>
public sealed record PartnerCompanyChange
{
    private PartnerCompanyChange(FederatedCompany? from, FederatedCompany? to)
    {
        From = from;
        To = to;
    }

    public FederatedCompany? From { get; }

    public FederatedCompany? To { get; }

    /// <summary>The company decided, the same before and after.</summary>
    public PartnerCompanyId Id => Known.Id;

    /// <summary>The company as it was, or as it is declared.</summary>
    public FederatedCompany Known => (From ?? To)!;

    /// <summary>The company as it is now, or as it was when it was withdrawn.</summary>
    public FederatedCompany Latest => (To ?? From)!;

    /// <summary>What the company was, then what it is.</summary>
    internal IEnumerable<FederatedCompany> States() => new[] { From, To }.OfType<FederatedCompany>();

    public bool Declares => From is null;

    public bool Withdraws => To is null;

    /// <summary>Whether it leaves the company as it was: there is nothing to trace.</summary>
    public bool ChangesNothing => From == To;

    /// <summary>Whether it gives the company a name it did not have; a declaration does.</summary>
    public bool Names => From?.Portal.Name != To?.Portal.Name;

    /// <summary>Whether it gives its portal an address it did not answer at; a declaration does.</summary>
    public bool Moves => From?.Portal.Addresses.Current != To?.Portal.Addresses.Current;

    /// <summary>
    /// The addresses it gives its portal: the new one; all of them for a declaration, that of its identifier with it when a file
    /// gives another one.
    /// </summary>
    public IEnumerable<PortalAddress> TakenAddresses => Latest.Portal.Addresses.Where(address => Moves && (Declares || address == Latest.Portal.Addresses.Current));

    /// <summary>Whether it has another issuer federate its people; a declaration does.</summary>
    public bool Federates => From?.Issuer != To?.Issuer;

    /// <summary>Whether it gives the company another administrator; a declaration does.</summary>
    public bool Entrusts => From?.Federation.Administrator != To?.Federation.Administrator;

    public static PartnerCompanyChange Declaring(FederatedCompany company) => new(null, company);

    public static PartnerCompanyChange Changing(FederatedCompany from, FederatedCompany to) => new(from, to);

    public static PartnerCompanyChange Withdrawing(FederatedCompany company) => new(company, null);
}
