using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ForgetExpiredProposalsCommand"/>: each team space holding proposals forgets those first submitted
/// before its own retention (EP-008-S06 AC-03, PRD §11 Données, H3). A team space keeps its proposals as long as its
/// traffic, the <c>traffic.retentionDays</c> of its <c>.foundry/config.yaml</c>, 7 days by default, since a proposal holds
/// values read from that traffic. The decision journal keeps what was decided on them (§11 Audit).
/// </summary>
public sealed class ForgetExpiredProposalsUseCase(
    IProposalRetention retentions,
    IKeptProposalsGateway proposals,
    TimeProvider clock,
    IProposalRetentionLog? log = null)
{
    private readonly IProposalRetentionLog log = log ?? new NoProposalRetentionLog();

    public async Task HandleAsync(ForgetExpiredProposalsCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var teamSpace in await proposals.TeamSpacesAsync(cancellationToken))
        {
            await ForgetAsync(teamSpace, now, cancellationToken);
        }
    }

    /// <summary>
    /// One team space at a time: one whose retention cannot be read, or whose proposals cannot be forgotten, is logged and
    /// kept for the next round, the others are forgotten all the same.
    /// </summary>
    private async Task ForgetAsync(TeamSpaceId teamSpace, DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            await proposals.ForgetSubmittedBeforeAsync(teamSpace,
                (await retentions.RetentionOfAsync(teamSpace, cancellationToken)).OldestKept(now), cancellationToken);
        }
        // Stryker disable once Logical : the pass-through of a host stop or a fatal failure, which no test provokes
        catch (Exception failed) when (failed is not (OutOfMemoryException or AccessViolationException) && !(failed is OperationCanceledException && cancellationToken.IsCancellationRequested))
        {
            log.NotForgotten(teamSpace.Value, Printable.Of(failed.Message));
        }
    }
}
