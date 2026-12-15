using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The pull request opened for a contract change, read back (E1.13): the correction must still be the one previewed, by
/// its digest (<see cref="ContractCorrectionOutdatedException"/>); its address is the last one the contract changes
/// journal keeps for its file and change (<see cref="OpenedPullRequestNotFoundException"/> when none), its branch the one
/// its revised file is delivered from. The use cases read the correction and the journal and pass them.
/// </summary>
internal static class OpenedContractChanges
{
    public static OpenedPullRequest Of(ContractCorrectionDraft correction, string previewed, ContractChange change,
        IReadOnlyList<ContractChangeDelivered> deliveries)
    {
        if (ContractCorrections.Digest(correction) != previewed)
        {
            throw new ContractCorrectionOutdatedException(correction.Contract);
        }

        var changed = new ChangedContract(change, new DocumentPath(correction.Path));
        var delivered = deliveries.LastOrDefault(entry => entry.Changed == changed)
            ?? throw new OpenedPullRequestNotFoundException(correction.Path);
        return new OpenedPullRequest(new Uri(delivered.Delivered.Address.Value, UriKind.RelativeOrAbsolute),
            new RevisedFile(changed.File, new FileRevision(correction.Current, correction.Revised)).Branch());
    }
}
