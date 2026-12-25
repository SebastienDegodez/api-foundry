using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>What the writing of the mocks of the partners reads (FR-604): what their views do, the texts of the contracts kept, whether a sandbox repository is declared; and the writer of the files. It forwards, and decides nothing.</summary>
internal sealed class PartnerMockProjectionSources(
    IPartnerContentSources content, IKeptContractTextsGateway texts, IKeptSandboxRepositoryGateway sandbox, IPartnerMockContracts contracts) : IPartnerMockProjectionSources
{
    public async Task<bool> HasSandboxAsync(CancellationToken cancellationToken) => await sandbox.CurrentAsync(cancellationToken) is not null;

    public Task<string?> ContractTextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => texts.TextOfAsync(api, cancellationToken);

    public Task<string> ContractsRevisionAsync(CancellationToken cancellationToken) => texts.RevisionAsync(cancellationToken);

    public PartnerMockFiles? Written(PartnerMockSource source) => contracts.Written(source);

    public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) => content.ReadAsync(api, cancellationToken);

    public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => content.TrafficOfAsync(api, cancellationToken);

    public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => content.ExampleRequestsOfAsync(api, cancellationToken);

    public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) => content.AnswersOfAsync(api, cancellationToken);

    public Task<MigrationGuideReviews> GuideReviewsOfAsync(ApiName api, CancellationToken cancellationToken) => content.GuideReviewsOfAsync(api, cancellationToken);

    public Task<ServiceEndAnnouncements> ServiceEndsOfAsync(ApiName api, CancellationToken cancellationToken) => content.ServiceEndsOfAsync(api, cancellationToken);

    public Task<IReadOnlyList<string>?> ConsumersAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) => content.ConsumersAsync(apis, cancellationToken);

    public Task<IReadOnlyList<string>?> TeamNamesAsync(CancellationToken cancellationToken) => content.TeamNamesAsync(cancellationToken);
}
