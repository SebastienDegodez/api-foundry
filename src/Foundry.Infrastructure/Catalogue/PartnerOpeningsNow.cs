using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The companies the platform knows now that an API is open to, by name, for what Team context asks of the partners (A4.2, A4.3).</summary>
internal static class PartnerOpeningsNow
{
    public static async Task<Func<ApiName, IReadOnlyList<NamedPartner>>> ReadAsync(
        IKeptPartnerDecisionsGateway decisions, IPartnerCompaniesGateway companies, CancellationToken cancellationToken)
    {
        var decided = await decisions.ReadAsync(cancellationToken);
        var known = await companies.ReadAsync(cancellationToken);
        return api => [.. known.Select(company => company.Declared)
            .Where(company => decided.IsOpen(new PartnerOpening(api, company.Id)))
            .Select(company => new NamedPartner(company.Id, company.Company.Name))];
    }
}
