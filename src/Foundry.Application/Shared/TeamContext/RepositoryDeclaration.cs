using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>The rule that a team space reads only the repositories its administrator bound to it (§11 Isolation).</summary>
public sealed class RepositoryDeclaration(ITeamBindings bindings)
{
    public bool MayRead(TeamSpaceId teamSpaceId, RepositoryName repository) => bindings.RepositoriesOf(teamSpaceId).Covers(repository);
}
