using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the declaration and of the change of a partner company (FR-603, Q2): which issuers may federate a partner company, read from the
/// settings of the instance (its own OIDC issuer) and from the identity of the administrator, whose issuer is internal.
/// </summary>
public interface IPartnerIssuerSettings
{
    PartnerDeclarationRules Rules();
}
