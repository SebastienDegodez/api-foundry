namespace Foundry.Domain.Catalogue;

/// <summary>
/// What the file of an exported partner company says (FR-601, FR-603): the company as it was declared or changed last, by the slug
/// that identifies it, and the APIs that were open to it. Neither a key, nor traffic, nor a person of an internal team.
/// </summary>
public sealed record PartnerCompanyExport(FederatedCompany Company, ExportedOpenings Openings);
