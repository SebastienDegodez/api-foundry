using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's <see cref="IMergesOnForge"/>: forwards each read and write to the automatic merges and to the forge. It
/// decides nothing and catches nothing: the rule is in <see cref="MergeAutomaticallyUseCase"/>.
/// </summary>
internal sealed class MergesOnForge(IAutomaticMergeRepository merges, IPullRequestMergesGateway forge) : IMergesOnForge
{
    public ValueTask SaveAsync(AutomaticMerge merge, CancellationToken cancellationToken) =>
        merges.SaveAsync(merge, cancellationToken);

    public ValueTask ForgetAsync(AutomaticMerge merge, CancellationToken cancellationToken) =>
        merges.ForgetAsync(merge, cancellationToken);

    public ValueTask<AutomaticMerge?> FindAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        merges.FindAsync(proposal, teamSpace, cancellationToken);

    public ValueTask<IReadOnlyList<AutomaticMerge>> AwaitingAsync(CancellationToken cancellationToken) =>
        merges.AwaitingAsync(cancellationToken);

    public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        forge.StatusOfAsync(pullRequest, cancellationToken);

    public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        forge.MergeAsync(pullRequest, cancellationToken);
}
