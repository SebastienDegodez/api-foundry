using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A partner company and the federation its people sign in with (FR-603): what a declaration declares.</summary>
public sealed record FederatedCompany(PartnerCompany Company, PartnerFederation Federation)
{
    public PartnerCompanyId Id => Company.Id;

    /// <summary>The name and the addresses of its portal.</summary>
    public PartnerPortal Portal => Company.Portal;

    /// <summary>The one issuer whose identities are of this company.</summary>
    public PartnerIssuer Issuer => Federation.Issuer;

    /// <summary>Whether this e-mail address is the one of the administrator declared; never for a company without one.</summary>
    public bool IsAdministeredBy(string? email) => Federation.Administrator?.Is(email) == true;

    /// <summary>This company, its portal and its federation changed: its identifier stays, whatever they become.</summary>
    public FederatedCompany Become(PartnerPortal portal, PartnerFederation federation) => new(Company with { Portal = portal }, federation);

    /// <summary>This company as it begins now, after the last withdrawal of its slug, if any.</summary>
    public FederatedCompany Beginning(PartnerCompanyDecisions journal) => this with { Company = Company with { Id = journal.Beginning(Id) } };
}
