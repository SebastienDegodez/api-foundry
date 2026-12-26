using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>Without a GitHub App, Foundry reads no repository: the pipeline of none is trusted.</summary>
internal sealed class NoPipelineRepositories : IPipelineRepositories
{
    public Task<ForgeRepository?> FindAsync(RepositoryName repository, CancellationToken cancellationToken) => Task.FromResult<ForgeRepository?>(null);
}
