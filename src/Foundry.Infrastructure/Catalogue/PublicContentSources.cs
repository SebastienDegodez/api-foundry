using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>What the writing of the « public » view reads of an API (A5.2, FR-607): what the partner views do, and the partner companies. It forwards, and decides nothing.</summary>
internal sealed class PublicContentSources(IPartnerContentSources content, IPartnerCompaniesGateway companies) : IPublicContentSources
{
    public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) => content.ReadAsync(api, cancellationToken);

    public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => content.TrafficOfAsync(api, cancellationToken);

    public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => content.ExampleRequestsOfAsync(api, cancellationToken);

    public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) => content.AnswersOfAsync(api, cancellationToken);

    public Task<IReadOnlyList<string>?> ConsumersAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) => content.ConsumersAsync(apis, cancellationToken);

    public Task<IReadOnlyList<string>?> TeamNamesAsync(CancellationToken cancellationToken) => content.TeamNamesAsync(cancellationToken);

    public Task<PartnerCompanies> CompaniesAsync(CancellationToken cancellationToken) => companies.ReadAsync(cancellationToken);
}
