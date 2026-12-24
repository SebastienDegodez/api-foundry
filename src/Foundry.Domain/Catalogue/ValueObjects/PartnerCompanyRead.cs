namespace Foundry.Domain.Catalogue;

/// <summary>
/// A partner company as an administrator read it before deciding (FR-603): its slug, and its revision, the last decision made
/// about it then. A decision made since refuses theirs (<see cref="PartnerCompanies.Decidable"/>).
/// </summary>
public sealed record PartnerCompanyRead(string Company, string? Revision);
