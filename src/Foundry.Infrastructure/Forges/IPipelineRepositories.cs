using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// What a forge answers, as Foundry's application, of a repository whose pipeline reads a contract (EP-007). A forge that does not answer is
/// <see cref="PipelineForgeUnavailableException"/>.
/// </summary>
internal interface IPipelineRepositories
{
    /// <summary>The repository that has this name now, or had it before it was renamed, with the one it has; none when Foundry's application cannot read it, or without an application.</summary>
    Task<ForgeRepository?> FindAsync(RepositoryName repository, CancellationToken cancellationToken);
}
