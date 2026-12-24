using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>The implementation of <see cref="IBoundTeamSpaces"/>: the team spaces the bindings of the instance name. No entry point.</summary>
public sealed class BoundTeamSpaces(IInstanceBindings bindings) : IBoundTeamSpaces
{
    public IReadOnlyList<TeamSpaceId> Bound() => bindings.Owners().TeamSpaces;
}
