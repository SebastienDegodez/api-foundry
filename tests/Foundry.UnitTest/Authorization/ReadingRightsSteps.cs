using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

// Bindings of the *-reading-rights features: each reading runs as a use case, without the HTTP API in front of it. The
// refused ones hold ports that note every call, so that a refusal that came after a reading fails the scenario.
namespace Foundry.UnitTest.Authorization;

/// <summary>One reading of a team space, run for this user on ports that note every call.</summary>
internal delegate Task Reading(UnreadPorts ports, TeamSpaceId space, IUserAuthorization user, CancellationToken cancellationToken);

[Binding]
[Scope(Tag = "reading-rights")]
public sealed class ReadingRightsSteps(UserRefusal refusal)
{
    private static readonly ProposalId Proposal = new("acme-payments-1.0");
    private static readonly ReviewItemKey Example = new(new OperationKey("GET /payments"), new ItemName("One payment"));

    private static readonly Dictionary<string, Reading> Readings = new(
        [
            .. ProposalReadings.ByName, .. DesignReadings.ByName, .. TeamSpaceReadings.ByName,
            .. ContractAuditsReadings.ByName, .. TrafficReadings.ByName, .. CatalogueReadings.ByName,
        ],
        StringComparer.Ordinal);

    private readonly InMemoryDecisionJournal journal = new();
    private readonly UnreadPorts ports = new();
    private DecisionHistoryViewModel? history;

    [Given(@"^une décision de (\S+) dans (\S+)$")]
    public void ADecision(string person, string space) => journal.Record(new TeamSpaceId(space), new ProposalItemDecided(
        new DecidedItem(Proposal, Example),
        new Ruling(Verdict.Accepted(), new DecisionStamp(new Reviewer(person), DateTimeOffset.Parse("2026-11-16T10:42:00Z", CultureInfo.InvariantCulture)))));

    [When(@"^\S+, (?:de )?(.+), lit les décisions de (\S+)$")]
    public async Task ReadDecisions(string person, string space) =>
        history = await new ListDecisionsUseCase(journal, new InMemoryProposalRepository(), SignedInUser.Described(person))
            .HandleAsync(ListDecisionsQuery.Of(new TeamSpaceId(space)), Token);

    [When(@"^\S+, (?:de )?(.+), demande à (\S+) « (.+) »$")]
    public async Task Ask(string person, string space, string reading) =>
        refusal.Refused = await Record.ExceptionAsync(() => Readings[reading](ports, new TeamSpaceId(space), SignedInUser.Described(person), Token));

    [Then(@"^elle voit (?:sa décision|la décision de Claire)$")]
    public void TheDecisionIsSeen() => Assert.Equal(Example, Assert.Single(history!.Entries).Item);

    [Then(@"^rien de \S+ n'a été lu$")]
    public void NothingWasRead() => Assert.Empty(ports.Calls);

    [Then(@"^sa lecture commence$")]
    public void TheReadingBegins()
    {
        Assert.IsType<PortCalledException>(refusal.Refused);
        Assert.NotEmpty(ports.Calls);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
