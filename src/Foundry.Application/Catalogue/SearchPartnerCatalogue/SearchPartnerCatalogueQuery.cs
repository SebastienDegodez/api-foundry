namespace Foundry.Application.Catalogue;

/// <summary>Query: the APIs, operations and fields of the « Portail partenaires » whose name a partner looks for, as they typed it (FR-106, NFR-07).</summary>
public sealed record SearchPartnerCatalogueQuery(string Text);
