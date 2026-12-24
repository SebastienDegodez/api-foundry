namespace Foundry.Application.Catalogue;

/// <summary>Read model: the file of an exported partner company, and the slug of the company, which names the file: letters, digits and hyphens alone.</summary>
public sealed record ExportedPartnerCompanyViewModel(string Company, string Document);
