using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The pull request opened for a contract change, read back (E1.13): the last delivery the contract changes journal keeps
/// for that change, subject and previewed digest, with the address and the branch the command journaled. An entry
/// journaled without its identifier never matches; none is <see cref="OpenedPullRequestNotFoundException"/>.
/// </summary>
internal static class OpenedContractChanges
{
    public static OpenedPullRequest Of(IReadOnlyList<ContractChangeDelivered> deliveries, ContractChange change, string subject, string previewed,
        string named)
    {
        var delivered = deliveries.LastOrDefault(entry => entry.Opens(change, subject, previewed))
            ?? throw new OpenedPullRequestNotFoundException(named);
        return new OpenedPullRequest(new Uri(delivered.Delivered.Address.Value, UriKind.RelativeOrAbsolute), delivered.Opening!.Branch);
    }
}
