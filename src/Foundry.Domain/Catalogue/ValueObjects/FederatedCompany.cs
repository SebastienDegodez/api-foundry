using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A partner company and the federation its people sign in with (FR-603): what a declaration declares.</summary>
public sealed record FederatedCompany(PartnerCompany Company, PartnerFederation Federation)
{
    public PartnerCompanyId Id => Company.Id;

    /// <summary>The one issuer whose identities are of this company.</summary>
    public PartnerIssuer Issuer => Federation.Issuer;

    /// <summary>Whether this e-mail address is the one of the administrator declared; never for a company without one.</summary>
    public bool IsAdministeredBy(string? email) => Federation.Administrator?.Is(email) == true;
}
