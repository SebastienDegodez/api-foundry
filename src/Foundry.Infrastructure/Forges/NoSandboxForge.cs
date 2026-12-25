using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>The sandbox repositories of an instance without a GitHub App: none can be read nor written (FR-604).</summary>
internal sealed class NoSandboxForge : ISandboxRepositoryForgeGateway
{
    public Task RequireRightsAsync(RepositoryName repository, CancellationToken cancellationToken) => throw NotServed(repository);

    public Task<SandboxReading> ReadAsync(RepositoryName repository, BranchName workflow, CancellationToken cancellationToken) => throw NotServed(repository);

    public Task ProposeAsync(RepositoryName repository, SandboxPullRequest pullRequest, CancellationToken cancellationToken) => throw NotServed(repository);

    public Task<bool> MergeAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken) => throw NotServed(repository);

    public Task CloseAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken) => throw NotServed(repository);

    private static SandboxForgeNotServedException NotServed(RepositoryName repository) => new(repository.Forge);
}
