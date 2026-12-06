using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>The path patterns of a team space, through <see cref="PathPatterns"/> (E2.8, E2.12). Reads only.</summary>
public sealed class ListPathPatternsUseCase(PathPatterns patterns)
{
    public PathPatternListViewModel List(TeamSpaceId teamSpaceId) => patterns.Of(teamSpaceId);
}
