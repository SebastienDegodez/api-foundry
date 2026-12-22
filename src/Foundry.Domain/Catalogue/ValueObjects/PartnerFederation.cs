namespace Foundry.Domain.Catalogue;

/// <summary>
/// How the people of a partner company sign in (FR-603): the issuer of their company, and its administrator, none for a
/// company the platform seeds as test data.
/// </summary>
public sealed record PartnerFederation(PartnerIssuer Issuer, PartnerAdministrator? Administrator);
