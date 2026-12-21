using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// A partner company as the platform declares it (FR-601, FR-603): its slug and the name its people and the owner teams read
/// (« Lumen Bank »). Before EP-006-S16, only the companies the platform seeds as test data exist.
/// </summary>
public sealed record PartnerCompany
{
    public PartnerCompany(PartnerCompanyId id, string name)
    {
        Id = id;
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("A partner company has a name", nameof(name)) : name.Trim();
    }

    public PartnerCompanyId Id { get; }

    public string Name { get; }
}
