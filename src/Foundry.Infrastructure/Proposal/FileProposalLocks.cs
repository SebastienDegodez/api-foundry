using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The locks of the proposals, held against the other replicas that share the folder too, by an exclusive lock file beside its automatic merge
/// (<see cref="AutomaticMergeFiles"/>). The system releases it when the replica dies. The file stays: removed while held, it
/// would let two replicas hold two files of one name.
/// </summary>
internal sealed class FileProposalLocks(string directory) : ProposalLocks
{
    private readonly string directory = Path.GetFullPath(directory);

    protected override async Task<IAsyncDisposable?> HoldAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var file = AutomaticMergeFiles.LockOf(directory, teamSpace, proposal);
        AutomaticMergeFiles.Prepare(file);
        return await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, cancellationToken, ReplicaPatience).ConfigureAwait(false);
    }
}
