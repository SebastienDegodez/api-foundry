namespace Foundry.Application.Catalogue;

/// <summary>Query: the portal of a partner company at its address, for the person signed in (FR-603, NFR-07); the company as the address names it.</summary>
public sealed record ReadPartnerPortalQuery(string Company);
