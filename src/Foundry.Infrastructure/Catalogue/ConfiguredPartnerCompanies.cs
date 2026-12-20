using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The partner companies the platform seeds as test data (FR-601, Q2), read once from the settings at the start, by name.</summary>
internal sealed class ConfiguredPartnerCompanies(IEnumerable<PartnerCompany> companies) : IPartnerCompanySettings
{
    private readonly IReadOnlyList<PartnerCompany> companies =
        [.. companies.OrderBy(company => company.Name, StringComparer.OrdinalIgnoreCase).ThenBy(company => company.Id.Value, StringComparer.Ordinal)];

    public IReadOnlyList<PartnerCompany> Companies() => companies;
}
