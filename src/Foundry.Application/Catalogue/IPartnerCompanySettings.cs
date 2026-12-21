using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the partner companies the platform declares, each with the name its people and the owner teams read (FR-601,
/// FR-603, Q2): before EP-006-S16, the companies seeded as test data alone; none in production before EP-006-S18.
/// </summary>
public interface IPartnerCompanySettings
{
    /// <summary>The companies declared, by name; none when the platform declares none.</summary>
    IReadOnlyList<PartnerCompany> Companies();
}
