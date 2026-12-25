namespace Foundry.Application.Catalogue;

/// <summary>Query: the « Changements » page of an API at the « Portail partenaires » (FR-609, FR-607), by its name as the address names it.</summary>
public sealed record ReadPartnerChangesQuery(string Api);
