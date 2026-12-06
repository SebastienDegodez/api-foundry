using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DecisionJournal;

/// <summary>
/// In-memory contract changes journal of the acceptance tests (internal gateway, in-memory by policy): one list per team
/// space, in the order deliveries were kept. Port of InMemoryContractChangeJournal.java.
/// </summary>
internal sealed class InMemoryContractChangeJournal : IContractChangeJournalGateway
{
    private readonly Dictionary<TeamSpaceId, List<ContractChangeDelivered>> journals = [];

    public void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered)
    {
        if (!journals.TryGetValue(teamSpaceId, out var journal))
        {
            journal = journals[teamSpaceId] = [];
        }

        journal.Add(delivered);
    }

    public IReadOnlyList<ContractChangeDelivered> Deliveries(TeamSpaceId teamSpaceId) =>
        journals.TryGetValue(teamSpaceId, out var journal) ? [.. journal] : [];
}
