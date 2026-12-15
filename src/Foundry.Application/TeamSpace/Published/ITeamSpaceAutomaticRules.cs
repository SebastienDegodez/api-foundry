using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of the rules a team space writes in its <c>.foundry/config.yaml</c> for what Foundry
/// decides on its own (E4.3, E1.13, E5.3): its confidence threshold, automatic acceptance and automatic merge, as a plain
/// record. Implemented by TeamSpaceAutomaticRules of Team context.
/// </summary>
public interface ITeamSpaceAutomaticRules
{
    /// <summary>Read again on every call, without blocking.</summary>
    ValueTask<AutomaticRules> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
