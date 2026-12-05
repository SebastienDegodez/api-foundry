using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>Who owns a repository: the team spaces the administrator bound it to; common when it is bound to none.</summary>
public sealed class IdentifyRepositoryOwnerUseCase(IInstanceBindings bindings)
{
    /// <summary>The owner of this repository; common when there is none.</summary>
    public ApiOwner Identify(RepositoryName? repository) =>
        repository is null ? ApiOwner.Common() : bindings.Owners().OwnerOf(repository);
}
