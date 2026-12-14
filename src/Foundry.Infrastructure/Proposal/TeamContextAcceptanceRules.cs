using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// Proposal's ports <see cref="ITeamAcceptanceRules"/> and <see cref="IConfidenceThresholds"/> answered by Team context's
/// published query <see cref="ITeamSpaceAutomaticRules"/> (E4.3, E1.13, E5.3): the keys <c>confidenceThreshold</c>,
/// <c>autoAccept</c> and <c>autoMerge</c> of the team space's <c>config.yaml</c>, translated into Proposal's model.
/// Decides nothing: whether a rule exists stays with <see cref="AcceptanceSetting"/>.
/// </summary>
internal sealed class TeamContextAcceptanceRules(ITeamSpaceAutomaticRules rules) : ITeamAcceptanceRules, IConfidenceThresholds
{
    async ValueTask<AcceptanceSetting> ITeamAcceptanceRules.OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var read = await rules.OfAsync(teamSpaceId, cancellationToken);
        return new AcceptanceSetting(read.AcceptanceAllowed, Threshold(read), read.MergeAllowed);
    }

    async ValueTask<ReviewThreshold> IConfidenceThresholds.OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        Threshold(await rules.OfAsync(teamSpaceId, cancellationToken));

    private static ReviewThreshold Threshold(AutomaticRules read) => new(read.Threshold, read.ThresholdValid);
}
