using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the automatic merges of the instance and the forge their pull requests live on (E4.3): what the rule of automatic
/// merge keeps, and what it asks of the forge. It holds no rule: <see cref="MergeAutomaticallyUseCase"/> decides.
/// </summary>
public interface IMergesOnForge
{
    /// <summary>Keeps that automatic merge.</summary>
    ValueTask SaveAsync(AutomaticMerge merge, CancellationToken cancellationToken);

    /// <summary>Forgets that automatic merge, whose proposal is no longer kept.</summary>
    ValueTask ForgetAsync(AutomaticMerge merge, CancellationToken cancellationToken);

    /// <summary>The automatic merge of that proposal of that team space; none when it has none.</summary>
    ValueTask<AutomaticMerge?> FindAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken);

    /// <summary>Every automatic merge still awaiting the forge.</summary>
    ValueTask<IReadOnlyList<AutomaticMerge>> AwaitingAsync(CancellationToken cancellationToken);

    /// <summary>What the forge says of that pull request.</summary>
    ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken);

    /// <summary>Asks the forge to merge that pull request, expecting the head commit Foundry pushed.</summary>
    ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken);
}
