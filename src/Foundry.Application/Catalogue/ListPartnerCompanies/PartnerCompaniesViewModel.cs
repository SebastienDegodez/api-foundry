namespace Foundry.Application.Catalogue;

/// <summary>Read model of the partner companies in the Administration (FR-603), by name.</summary>
public sealed record PartnerCompaniesViewModel(IReadOnlyList<PartnerCompanyViewModel> Companies);

/// <summary>
/// One partner company: its slug, its name, the issuer that federates its people, its administrator, and who declared it and
/// when; no administrator, nobody and no date for a company the platform seeds by its settings.
/// </summary>
public sealed record PartnerCompanyViewModel(string Company, string Name, string Issuer, string? Administrator, string? DeclaredBy, DateTimeOffset? DeclaredAt);
