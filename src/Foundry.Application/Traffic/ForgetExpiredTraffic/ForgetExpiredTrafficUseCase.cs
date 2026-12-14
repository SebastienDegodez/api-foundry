using Foundry.Application.Shared.TeamContext;

namespace Foundry.Application.Traffic;

/// <summary>
/// Forgets, in every team space, the traffic its retention no longer keeps, even when no export arrives to do it (§11
/// Données, H3): each team space the log keeps traffic for forgets what is older than its own retention.
/// </summary>
public sealed class ForgetExpiredTrafficUseCase(ITeamTrafficSettingsGateway settings, IExchangeLog log, TimeProvider clock)
{
    public void Forget()
    {
        var now = clock.GetUtcNow();
        foreach (var teamSpace in log.TeamSpaces())
        {
            log.ForgetBefore(teamSpace, settings.SettingsOf(teamSpace).Retention.OldestKept(now));
        }
    }
}
