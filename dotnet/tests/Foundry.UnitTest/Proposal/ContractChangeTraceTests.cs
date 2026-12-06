using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What contract-correction.feature does not reach (E1.13): an opening the contract changes journal cannot keep never
/// undoes the pull request, and the line it logs is printable. Port of the contract of Java's ContractChangeTrace.
/// </summary>
public sealed class ContractChangeTraceTests
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly OpenedPullRequest Opened = new(new Uri("https://github.com/payments/order-api/pull/3"), new BranchName("foundry/openapi-1a2b3c4d"));

    [Fact]
    public void AnOpeningIsKeptInTheNameOfItsAuthorWithItsAddress()
    {
        InMemoryContractChangeJournal journal = new();
        FixedDecisionClock clock = new();
        ContractChangeTrace trace = new(journal, clock);

        trace.Trace(PaymentsTeam, new Reviewer("ines"), new ChangedContract(ContractChange.Update, new DocumentPath("openapi.yaml")), Opened);

        var kept = Assert.Single(journal.Deliveries(PaymentsTeam));
        Assert.Equal(
            new ContractChangeDelivered(
                new ChangedContract(ContractChange.Update, new DocumentPath("openapi.yaml")),
                new ContractChangeDelivered.DeliveredBy(new PullRequestAddress("https://github.com/payments/order-api/pull/3"), new DecisionStamp(new Reviewer("ines"), clock.Now()))),
            kept);
    }

    [Fact]
    public void AnOpeningTheJournalCannotKeepIsLoggedPrintableAndTheOpeningStands()
    {
        RecordedWarnings log = new();
        ContractChangeTrace trace = new(new FullJournal("journal\nfull"), new FixedDecisionClock(), log);

        trace.Trace(PaymentsTeam, new Reviewer("ines"), new ChangedContract(ContractChange.Correction, new DocumentPath("api/openapi.yaml")), Opened);

        Assert.Equal(["The pull request of api/openapi.yaml opened; the journal could not keep it: journal\\u000afull"], log.Messages);
    }

    [Fact]
    public void AnOpeningTheJournalCannotKeepIsForgottenWhenNoLogIsGiven()
    {
        ContractChangeTrace trace = new(new FullJournal("journal full"), new FixedDecisionClock());

        var untraced = Record.Exception(() => trace.Trace(PaymentsTeam, new Reviewer("ines"), new ChangedContract(ContractChange.Correction, new DocumentPath("openapi.yaml")), Opened));

        Assert.Null(untraced);
    }

    private sealed class FullJournal(string failure) : IContractChangeJournalGateway
    {
        public void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered) => throw new InvalidOperationException(failure);

        public IReadOnlyList<ContractChangeDelivered> Deliveries(TeamSpaceId teamSpaceId) => [];
    }

    private sealed class RecordedWarnings : IContractChangeLog
    {
        public List<string> Messages { get; } = [];

        public void JournalNotKept(string file, string? failure) => Messages.Add(ContractChangeLogTexts.JournalNotKept(file, failure));
    }
}
