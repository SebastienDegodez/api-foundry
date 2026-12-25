using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// What the pass of the partner views reads of an API (FR-607, FR-609): it forwards to the operations kept, to the journals of
/// the migration guides and of the ends of service, to the consumers the traffic shows and to the names Team context knows, and
/// decides nothing.
/// </summary>
internal sealed class PartnerContentSources(
    IKeptApiOperationsGateway operations, IKeptMigrationGuideReviewsGateway reviews, IKeptServiceEndsGateway ends, IKeptConsumersGateway consumers, ITeamSpaceNames teams) : IPartnerContentSources
{
    public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) => operations.ReadAsync(api, cancellationToken);

    public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => operations.TrafficOfAsync(api, cancellationToken);

    public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        operations.ExampleRequestsOfAsync(api, cancellationToken);

    public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) => operations.AnswersOfAsync(api, cancellationToken);

    public Task<MigrationGuideReviews> GuideReviewsOfAsync(ApiName api, CancellationToken cancellationToken) => reviews.ReadAsync(api, cancellationToken);

    public Task<ServiceEndAnnouncements> ServiceEndsOfAsync(ApiName api, CancellationToken cancellationToken) => ends.ReadAsync(api, cancellationToken);

    public Task<IReadOnlyList<string>?> ConsumersAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
        consumers.ConsumersAsync(apis, cancellationToken);

    public async Task<IReadOnlyList<string>?> TeamNamesAsync(CancellationToken cancellationToken) =>
        await teams.KnownAsync(cancellationToken) is { } known ? [.. known.Names, .. known.Repositories.SelectMany(InternalNames.NamesOf)] : null;
}
