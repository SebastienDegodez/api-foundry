using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>What tells how the mocks of an API stand (FR-604): the repository and the mocks last written, the workflow on the forge, and what Microcks serves, read there with reads only.</summary>
internal sealed class PartnerMockStandingSources(
    IKeptSandboxRepositoryGateway sandbox, IKeptPartnerMocksGateway mocks, IKeptVisibilitiesGateway visibilities, ISandboxRepositoryStateGateway forge, MicrocksPartnerMocks microcks)
    : IPartnerMockStandingSources
{
    private static readonly BranchName Nothing = new("foundry/workflow");

    public Task<SandboxRepository?> CurrentAsync(CancellationToken cancellationToken) => sandbox.CurrentAsync(cancellationToken);

    public Task<PartnerMocks?> MocksOfAsync(PartnerCompanyId company, CancellationToken cancellationToken) => mocks.MocksOfAsync(company, cancellationToken);

    public async Task<bool?> HasWorkflowAsync(RepositoryName repository, CancellationToken cancellationToken)
    {
        try
        {
            return (await forge.ReadAsync(repository, Nothing, cancellationToken)).HasWorkflow;
        }
        catch (Exception unread) when (unread is SandboxForgeUnavailableException or SandboxForgeNotServedException or SandboxRepositoryNotReachableException or SandboxRightMissingException)
        {
            return null;
        }
    }

    public Task<IReadOnlyList<ServedPartnerMock>?> ServedAsync(IReadOnlyCollection<PartnerMockName> names, CancellationToken cancellationToken) =>
        microcks.ServedAsync(names, cancellationToken);

    public Task<VisibilityDecisions> VisibilityOfAsync(ApiName api, CancellationToken cancellationToken) => visibilities.ReadAsync(api, cancellationToken);
}
