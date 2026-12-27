using Foundry.Application.Shared;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// The tokens of the traffic of the team spaces, that of a space archived designating none until it is restored (A2.2): its exports are refused
/// before they are decompressed or parsed, once their body is received, and nothing of them is kept. What designates a space for the bounds of the receiver alone reads no journal; every
/// export is asked again here before it is queued.
/// </summary>
internal sealed class TokensOfOpenSpaces(ITrafficTokensGateway tokens, IArchivedSpaces archives) : ITrafficTokensGateway
{
    public TeamSpaceId? TeamSpaceOf(TrafficToken token) => tokens.TeamSpaceOf(token);

    public TrafficToken? TokenOf(TeamSpaceId teamSpaceId) => tokens.TokenOf(teamSpaceId);

    public async ValueTask<TeamSpaceId?> TeamSpaceOfAsync(TrafficToken token, CancellationToken cancellationToken) =>
        await tokens.TeamSpaceOfAsync(token, cancellationToken) is { } space && !(await archives.ReadAsync(cancellationToken)).Contain(space) ? space : null;

    public ValueTask<TrafficToken?> TokenOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => tokens.TokenOfAsync(teamSpaceId, cancellationToken);
}
