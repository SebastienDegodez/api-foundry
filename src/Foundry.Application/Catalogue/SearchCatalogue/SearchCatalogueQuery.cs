namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the APIs, operations and fields of the catalogue whose name a person looks for, as they typed it (FR-106): every
/// word typed starts a word of the name, without case nor accents (Q1).
/// </summary>
public sealed record SearchCatalogueQuery(string Text);
