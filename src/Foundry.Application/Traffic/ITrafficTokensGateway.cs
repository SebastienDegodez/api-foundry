using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// Port: the team tokens an administrator issued: each designates exactly one team space (E2.7). Never logs nor returns
/// a token it was not asked for.
/// </summary>
public interface ITrafficTokensGateway
{
    /// <summary>The team space the token designates; none for a token not issued.</summary>
    TeamSpaceId? TeamSpaceOf(TrafficToken token);

    /// <summary>The token issued to the team space, if any.</summary>
    TrafficToken? TokenOf(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="TeamSpaceOf"/>.</summary>
    ValueTask<TeamSpaceId?> TeamSpaceOfAsync(TrafficToken token, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="TokenOf"/>.</summary>
    ValueTask<TrafficToken?> TokenOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
