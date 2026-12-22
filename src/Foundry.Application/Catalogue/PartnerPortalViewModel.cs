namespace Foundry.Application.Catalogue;

/// <summary>The portal of a partner company at its address (FR-603): the slug and the name of the company, nothing else of it.</summary>
public sealed record PartnerPortalViewModel(string Company, string Name);
