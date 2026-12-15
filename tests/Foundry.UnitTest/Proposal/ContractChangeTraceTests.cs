using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.DecisionJournal;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What contract-correction.feature does not reach (E1.13): an opening the contract changes journal cannot keep never
/// undoes the pull request, and the line it logs is printable.
/// </summary>
public sealed class ContractChangeTraceTests
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly OpenedPullRequest Opened = new(new Uri("https://github.com/payments/order-api/pull/3"), new BranchName("foundry/openapi-1a2b3c4d"));

    [Fact]
    public async Task AnOpeningTheJournalCannotKeepIsLoggedAsAPrintableLine()
    {
        RecordedWarnings log = new();
        await Traced(new ContractChangeJournal(new FullJournal("journal\nfull"), new FixedDecisionClock(), log, new PublishedEvents()),
            new ChangedContract(ContractChange.Correction, new DocumentPath("api/openapi.yaml")));

        Assert.Equal(["The pull request of api/openapi.yaml opened; the journal could not keep it: journal\\u000afull"], log.Messages);
    }

    [Fact]
    public async Task AnOpeningTheJournalCannotKeepIsForgottenWhenItsLogKeepsNothing()
    {
        IContractChangeJournal journal = new ContractChangeJournal(new FullJournal("journal full"), new FixedDecisionClock(), TraceDoubles.SilentContractChangeLog(), new PublishedEvents());

        var untraced = await Record.ExceptionAsync(() => Traced(journal, new ChangedContract(ContractChange.Correction, new DocumentPath("openapi.yaml"))));

        Assert.Null(untraced);
    }

    private static Task Traced(IContractChangeJournal journal, ChangedContract changed) =>
        ContractChangeTraces.TraceAsync(delivered => journal.RecordAsync(PaymentsTeam, delivered, TestContext.Current.CancellationToken), journal.NotKept,
            journal.Now(), new Reviewer("ines"), changed, Opened, new ContractChangeDelivered.OpenedBy("git:openapi.yaml", "digest", new BranchName("foundry/openapi")));

    private sealed class FullJournal(string failure) : IContractChangeJournalGateway
    {
        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken) =>
            ValueTask.FromException(new InvalidOperationException(failure));

        public ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ContractChangeDelivered>>([]);
    }

    private sealed class RecordedWarnings : IContractChangeLog
    {
        public List<string> Messages { get; } = [];

        public void JournalNotKept(string file, string? failure) => Messages.Add(ContractChangeLogTexts.JournalNotKept(file, failure));
    }
}
