namespace Foundry.Application.Catalogue;

/// <summary>Read model of the « Portail partenaires » (FR-601): the caller's company, its slug and its name, and the APIs open to it, by name.</summary>
public sealed record PartnerCatalogueViewModel(string Company, string Name, IReadOnlyList<PartnerApiViewModel> Apis);
