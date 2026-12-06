using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.ContractCorrection;
using static Foundry.UnitTest.ContractCorrection.CorrectedContracts;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What contract-correction.feature does not reach (E1.13): a journal that cannot keep the opening of a correction's pull
/// request never undoes it, so the person still gets its address (E1.5). Port of the Java PullRequestTraceTest, for the
/// correction.
/// </summary>
public sealed class OpenContractCorrectionPullRequestTests
{
    private const string File = "openapi.yaml";
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");

    [Fact]
    public void AnOpeningTheJournalCannotKeepStillAnswersThePullRequest()
    {
        var sources = new CorrectionSources();
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, OrderRepository);
        sources.Commit(ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File), WithBothDefects(), Outline(0, Adress, false));
        sources.Revise(WithBothDefects(), Corrected());
        var wiring = new CorrectionWiring(sources);
        var previewed = wiring.Preview("git:" + File);
        FullJournal journal = new();
        var openPullRequest = wiring.OpenPullRequest(new ContractChangeTrace(journal, new FixedDecisionClock()));

        var opened = openPullRequest.Handle(new OpenContractCorrectionPullRequestCommand(PaymentsTeam, previewed.Contract, previewed.Digest, new Reviewer("ines")));

        Assert.Equal(new Uri("https://github.com/payments/order-api/pull/1"), opened.Address);
        Assert.Equal(previewed.Branch, opened.Branch.Value);
        Assert.Equal(1, journal.Asked);
    }

    [Fact]
    public void ACorrectionThatChangesNoLineOpensNoPullRequest()
    {
        var sources = new CorrectionSources();
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, OrderRepository);
        sources.Commit(ContractLocation.Of(Forge.GitHub, OrderRepository.Value, "main", File), Corrected(), Outline(0, Address, true));
        var wiring = new CorrectionWiring(sources);
        var previewed = wiring.Preview("git:" + File);
        var openPullRequest = wiring.OpenPullRequest(new ContractChangeTrace(new InMemoryContractChangeJournal(), new FixedDecisionClock()));

        Assert.Equal("git:" + File, Assert.Throws<ContractCorrectionEmptyException>(() => openPullRequest.Handle(
            new OpenContractCorrectionPullRequestCommand(PaymentsTeam, previewed.Contract, previewed.Digest, new Reviewer("ines")))).Contract);
    }

    private sealed class FullJournal : IContractChangeJournalGateway
    {
        public int Asked { get; private set; }

        public void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered)
        {
            Asked++;
            throw new InvalidOperationException("journal full");
        }

        public IReadOnlyList<ContractChangeDelivered> Deliveries(TeamSpaceId teamSpaceId) => [];
    }
}
