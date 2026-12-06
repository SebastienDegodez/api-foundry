using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;

namespace Foundry.UnitTest.Proposal;

/// <summary>The contract changes of a team space, most recent first (E1.13, §11 Isolation). Port of ListContractChangesTest.java.</summary>
public sealed class ListContractChangesTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private readonly InMemoryContractChangeJournal journal = new();
    private readonly ListContractChangesUseCase list;

    public ListContractChangesTests() => list = new ListContractChangesUseCase(journal);

    [Fact]
    public void ListsTheMostRecentOpeningFirstByTheTimeItWasOpenedAt()
    {
        journal.Record(Payments, Delivered(ContractChange.Correction, "pull/1", "2026-12-04T09:00:00Z"));
        journal.Record(Payments, Delivered(ContractChange.Update, "pull/3", "2026-12-04T11:00:00Z"));
        journal.Record(Payments, Delivered(ContractChange.Update, "pull/2", "2026-12-04T10:00:00Z"));

        Assert.Equal(["pull/3", "pull/2", "pull/1"], Addresses(Payments));
    }

    [Fact]
    public void ListsNothingOfAnotherTeamSpace()
    {
        journal.Record(Payments, Delivered(ContractChange.Correction, "pull/1", "2026-12-04T09:00:00Z"));

        Assert.Empty(Addresses(new TeamSpaceId("claims-team")));
    }

    private List<string> Addresses(TeamSpaceId teamSpace) =>
        [.. list.Handle(new ListContractChangesQuery(teamSpace)).Deliveries.Select(delivered => delivered.Delivered.Address.Value)];

    private static ContractChangeDelivered Delivered(ContractChange change, string address, string at) =>
        new(new ChangedContract(change, new DocumentPath("openapi.yaml")),
            new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(address), new DecisionStamp(new Reviewer("ines"), DateTimeOffset.Parse(at, System.Globalization.CultureInfo.InvariantCulture))));
}
