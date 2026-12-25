using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>What tells how the mocks of an API stand (FR-604): each is read where it is, none is kept twice.</summary>
public interface IPartnerMockStandingSources : IKeptSandboxRepositoryGateway, IKeptPartnerMocksGateway
{
    /// <summary>Whether the workflow is on the default branch of this repository; none when its forge does not tell.</summary>
    Task<bool?> HasWorkflowAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>What Microcks serves under each of these names, every version of it; none when Microcks cannot be read.</summary>
    Task<IReadOnlyList<ServedPartnerMock>?> ServedAsync(IReadOnlyCollection<PartnerMockName> mocks, CancellationToken cancellationToken);

    /// <summary>The decisions on the visibility of this API.</summary>
    Task<VisibilityDecisions> VisibilityOfAsync(ApiName api, CancellationToken cancellationToken);
}

/// <summary>
/// A version of a mock as Microcks serves it: the print of its contract, how many examples it answers with, and the instant
/// of its last import, none when Microcks does not tell it.
/// </summary>
public sealed record ServedPartnerMock(PartnerMockName Name, ApiVersion Version, PartnerMockPrint Contract, int Examples, DateTimeOffset? ImportedAt);
