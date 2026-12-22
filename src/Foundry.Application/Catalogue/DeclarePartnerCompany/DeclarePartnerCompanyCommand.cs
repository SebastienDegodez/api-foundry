using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: an administrator of the instance declares a partner company, with the issuer that federates its people and its
/// administrator, by a traced decision (FR-603, Q1); their name and the identifier given by the entry point.
/// </summary>
public sealed record DeclarePartnerCompanyCommand(PartnerDeclarationId Id, FederatedCompany Company, PartnerDecider By);
