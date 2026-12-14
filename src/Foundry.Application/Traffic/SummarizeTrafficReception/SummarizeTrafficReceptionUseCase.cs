using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// The traffic listener of this team space as its Sources screen shows it (PRD §19, Sources, zones 3 and 4): this team
/// space's reception report over what its retention keeps, and how it reads its traffic; its token only masked (E2.7,
/// §11 Isolation); whether its reception is switched off (E2.5).
/// </summary>
public sealed class SummarizeTrafficReceptionUseCase(IExchangeLog log, ITeamTrafficSettingsGateway settings, ITrafficTokensGateway tokens, TimeProvider clock)
{
    public TrafficReceptionSummaryViewModel Summarize(TeamSpaceId teamSpaceId)
    {
        var teamSettings = settings.SettingsOf(teamSpaceId);
        var history = log.History(teamSpaceId).KeptSince(teamSettings.Retention.OldestKept(clock.GetUtcNow()));
        var exchanges = history.Exchanges();
        return new TrafficReceptionSummaryViewModel(
            history.LastReceivedAt(),
            exchanges.Count,
            history.IgnoredCount(),
            exchanges.IncompleteCount,
            tokens.TokenOf(teamSpaceId)?.Masked(),
            [.. teamSettings.Bodies.Request.Names],
            [.. teamSettings.Bodies.Response.Names],
            teamSettings.Retention.Days,
            !settings.ReceptionOf(teamSpaceId).Receives());
    }
}
