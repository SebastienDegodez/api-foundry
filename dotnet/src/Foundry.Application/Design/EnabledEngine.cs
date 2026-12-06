using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// An AI engine the instance enables (E4.5): its provider, its model, the team spaces it serves and its connection as
/// the administrator reads it.
/// </summary>
public sealed record EnabledEngine(AiProvider Provider, string Model, EnabledSpaces Spaces, EngineConnection Connection)
{
    /// <summary>Whether it is the engine of this provider for this team space.</summary>
    public bool Serves(AiProvider wanted, TeamSpaceId teamSpaceId) => Provider.Equals(wanted) && Spaces.Admits(teamSpaceId);
}
