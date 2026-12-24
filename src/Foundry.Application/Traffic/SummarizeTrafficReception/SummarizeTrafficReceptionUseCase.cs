using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// The traffic listener of this team space as its Sources screen shows it (PRD §19, Sources, zones 3 and 4): this team
/// space's reception report over what its retention keeps, and how it reads its traffic; its token only masked (E2.7,
/// §11 Isolation); whether its reception is switched off (E2.5). Only a member of the
/// team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class SummarizeTrafficReceptionUseCase(
    IExchangeLog log, ITrafficSettings settings, ITrafficTokensGateway tokens, TimeProvider clock, IUserAuthorization user)
{
    public async ValueTask<TrafficReceptionSummaryViewModel> SummarizeAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        var teamSettings = await settings.SettingsOfAsync(teamSpaceId, cancellationToken);
        var history = (await log.HistoryAsync(teamSpaceId, cancellationToken)).KeptSince(teamSettings.Retention.OldestKept(clock.GetUtcNow()));
        var exchanges = history.Exchanges();
        var token = await tokens.TokenOfAsync(teamSpaceId, cancellationToken);
        var reception = await settings.ReceptionOfAsync(teamSpaceId, cancellationToken);
        return new TrafficReceptionSummaryViewModel(
            history.LastReceivedAt(),
            exchanges.Count,
            history.IgnoredCount(),
            exchanges.IncompleteCount,
            token?.Masked(),
            [.. teamSettings.Bodies.Request.Names],
            [.. teamSettings.Bodies.Response.Names],
            teamSettings.Retention.Days,
            !reception.Receives());
    }
}
