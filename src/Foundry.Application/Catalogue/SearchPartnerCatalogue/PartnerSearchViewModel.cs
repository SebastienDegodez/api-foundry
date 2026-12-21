namespace Foundry.Application.Catalogue;

/// <summary>Read model of the search of the « Portail partenaires »: the APIs found, by name; none for a term that names no API open to the company.</summary>
public sealed record PartnerSearchViewModel(IReadOnlyList<PartnerApiViewModel> Results);
