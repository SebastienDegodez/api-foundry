using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.Authorization;

/// <summary>
/// The partner companies a test needs, seeded, each federated by the issuer given, else by <c>https://sso.&lt;slug&gt;.example</c>:
/// as the collection, and as the port that reads it.
/// </summary>
internal sealed class PartnersOf(params PartnerCompany[] companies) : IPartnerCompaniesGateway
{
    public Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken) =>
        Task.FromResult(PartnerCompanies.Of(companies.Select(company => Seeded(company, $"https://sso.{company.Id.Value}.example"))));

    /// <summary>This one company, federated by this issuer.</summary>
    public static PartnerCompanies Federated(PartnerCompany company, string issuer) => PartnerCompanies.Of([Seeded(company, issuer)]);

    private static PartnerDeclaration Seeded(PartnerCompany company, string issuer) =>
        new(new FederatedCompany(company, new PartnerFederation(PartnerIssuer.Of(issuer), null)), null);
}
