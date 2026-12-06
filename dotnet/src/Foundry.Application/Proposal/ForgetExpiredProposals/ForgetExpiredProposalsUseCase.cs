using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ForgetExpiredProposalsCommand"/>: each team space holding proposals forgets those first submitted
/// before its own retention (EP-008-S06 AC-03, PRD §11 Données, H3). A team space keeps its proposals as long as its
/// traffic, the <c>traffic.retentionDays</c> of its <c>.foundry/config.yaml</c>, 7 days by default, since a proposal holds
/// values read from that traffic. The decision journal keeps what was decided on them (§11 Audit).
/// </summary>
public sealed class ForgetExpiredProposalsUseCase(
    ITeamTrafficSettingsGateway settings,
    IKeptProposalsGateway proposals,
    TimeProvider clock,
    IProposalRetentionLog? log = null)
{
    private readonly IProposalRetentionLog log = log ?? new NoProposalRetentionLog();

    public void Handle(ForgetExpiredProposalsCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var now = clock.GetUtcNow();
        foreach (var teamSpace in proposals.TeamSpaces())
        {
            Forget(teamSpace, now);
        }
    }

    /// <summary>
    /// One team space at a time: one whose retention cannot be read, or whose proposals cannot be forgotten, is logged and
    /// kept for the next round, the others are forgotten all the same.
    /// </summary>
    private void Forget(TeamSpaceId teamSpace, DateTimeOffset now)
    {
        try
        {
            proposals.ForgetSubmittedBefore(teamSpace, settings.SettingsOf(teamSpace).Retention.OldestKept(now));
        }
        catch (Exception failed) when (failed is not (OutOfMemoryException or AccessViolationException))
        {
            log.NotForgotten(teamSpace.Value, Printable.Of(failed.Message));
        }
    }
}
