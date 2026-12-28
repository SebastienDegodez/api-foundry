// Bindings of proposed-contracts.feature: the traffic of a flow is kept in the in-memory OrdersTraffic as the OTLP reception
// keeps it, each flow's from its recorded session (RecordedTraffic); its path patterns are confirmed through
// Test design's ConfirmPathPatternUseCase; the contract is proposed through Proposal and decision's
// PreviewTrafficContractUseCase, then listed, read again, accepted and rejected through ListProposedContractsUseCase,
// RetrieveProposedContractUseCase, AcceptProposedContractUseCase and RejectProposedContractUseCase; the decisions are read
// back through ListDecisionsUseCase and the flows through BindTrafficFlowsUseCase. Every use case is built by Start(), as
// the composition root builds it: a redeployment of Foundry builds them all again over the same kept traffic, decisions
// and proposed contracts. A proposed contract is the one the preview named (its digest), never looked up in the list the
// scenario checks. The format checks pass (ScriptedDeliveryChecks); the clock is moved only by the steps that give a time. A label of
// the team space is rendered with the product's French labels (MessageBundle), never a table of these bindings.
// Scenario names start with their number (S1_, S2_).
using Foundry.UnitTest.Authorization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.ContractFromTraffic;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.PathPatternDecisions;
using Reqnroll;
using static Foundry.UnitTest.ContractFromTraffic.OrdersTraffic;

namespace Foundry.UnitTest.ProposedContracts;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ProposedContractsSteps
{
    private const string Date = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";
    private const string AnyDate = @"\d{4}-\d{2}-\d{2}";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly Reviewer Ines = new("Inès");
    private static readonly Decider InesDecides = new("Inès");
    private static readonly Dictionary<string, string> Types = new() { ["texte"] = "string" };

    /// <summary>The operation a decision on a whole proposed contract names: every operation of it.</summary>
    private static readonly OperationKey EveryOperation = new("*");
    private static readonly Dictionary<string, VerdictKind> Verdicts = new()
    {
        ["l'acceptation"] = VerdictKind.Accepted,
        ["le rejet"] = VerdictKind.Rejected,
    };

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly OrdersTraffic traffic = new();
    private readonly InMemoryPathDecisions patterns = new();
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly InMemoryDecisionJournal journal = new();
    private readonly InMemoryProposalStore proposals = new();
    private readonly InMemoryProposedContractStore proposedContracts = new();
    private readonly FixedDecisionClock clock = new();

    private Foundry foundry;
    private TeamSpaceId team = new("payments-team");
    private string? flow;
    private IReadOnlyList<string> operations = [];
    private TrafficContractPreview? preview;
    private DateTimeOffset clockAtProposal;
    private ProposedContractViewModel? reread;

    private readonly UserRefusal refusedUser;

    public ProposedContractsSteps(UserRefusal refusedUser)
    {
        this.refusedUser = refusedUser;
        foundry = Start();
    }

    [Given(@"^le flux (payment-webhooks) de ([a-z-]+), sans contrat, avec (\d+) appels de recette sur (\d+) opérations : (.+)$")]
    public async Task TheRecordedFlowWithOperations(string flowName, string teamSpace, int calls, int count, string listed)
    {
        var session = RecordedTraffic.Of(flowName);
        Assert.Equal(calls, session.Count);
        operations = [.. listed.Split(['«', '»'], StringSplitOptions.TrimEntries).Where((_, index) => index % 2 == 1)];
        Assert.Equal(count, operations.Count);
        Assert.Equal(operations.Order(StringComparer.Ordinal), session.Operations().Order(StringComparer.Ordinal));
        await Receive(flowName, teamSpace, session);
    }

    [Given(@"^le flux (payment-webhooks) de ([a-z-]+), sans contrat, dont les appels portent (\w+) « ([^»]+) » et (\w+) « ([^»]+) »$")]
    public async Task TheRecordedFlowCarrying(string flowName, string teamSpace, string firstField, string firstValue, string secondField, string secondValue)
    {
        var session = RecordedTraffic.Of(flowName);
        Assert.Contains(Carried(firstField, firstValue), session.Text, StringComparison.Ordinal);
        Assert.Contains(Carried(secondField, secondValue), session.Text, StringComparison.Ordinal);
        operations = session.Operations();
        await Receive(flowName, teamSpace, session);
    }

    [Given(@"^son contrat proposé enregistré le " + Date + " à " + Time + "(?:, en attente de relecture)?$")]
    public async Task ItsContractIsProposed(string date, string time)
    {
        clock.Set(At(date, time));
        await Propose();
    }

    [Given(@"^le contrat proposé du flux ([a-z-]+) en attente de relecture$")]
    public async Task TheProposedContractOfTheFlow(string flowName)
    {
        var session = RecordedTraffic.Of(flowName);
        operations = session.Operations();
        await Receive(flowName, team.Value, session);
        await Propose();
    }

    [When(@"^Inès ouvre son espace d'équipe le " + AnyDate + ", après un redéploiement de Foundry$")]
    public void InesOpensHerTeamSpaceAfterARedeployment() => foundry = Start();

    [When(@"^Inès relit le contrat proposé de ([a-z-]+) dans son espace d'équipe le " + AnyDate + "$")]
    public async Task InesReadsTheProposedContract(string flowName) =>
        reread = await foundry.Retrieve.HandleAsync(new RetrieveProposedContractQuery(team, ProposedId(flowName)), TestContext.Current.CancellationToken);

    [When(@"^Inès l'accepte le " + Date + " à " + Time + "$")]
    public async Task InesAccepts(string date, string time)
    {
        clock.Set(At(date, time));
        await foundry.Accept.HandleAsync(new AcceptProposedContractCommand(team, new ProposedContractId(ProposedId(flow!)), Ines), TestContext.Current.CancellationToken);
    }

    [When(@"^Inès le rejette le " + Date + " à " + Time + "$")]
    public async Task InesRejects(string date, string time)
    {
        clock.Set(At(date, time));
        await foundry.Reject.HandleAsync(new RejectProposedContractCommand(team, new ProposedContractId(ProposedId(flow!)), Ines, DecisionReason.None()), TestContext.Current.CancellationToken);
    }

    [When(@"^Karim, Lecteur de ([a-z-]+), (accepte|rejette) le contrat proposé$")]
    public async Task AReaderDecides(string space, string decision)
    {
        var reader = SignedInUser.ReaderOf(space);
        var id = new ProposedContractId(ProposedId(flow!));
        var karim = new Reviewer("Karim");
        refusedUser.Refused = await Record.ExceptionAsync(() => decision == "accepte"
            ? new AcceptProposedContractUseCase(proposedContracts, journal, clock, reader)
                .HandleAsync(new AcceptProposedContractCommand(team, id, karim), TestContext.Current.CancellationToken)
            : new RejectProposedContractUseCase(proposedContracts, journal, clock, reader)
                .HandleAsync(new RejectProposedContractCommand(team, id, karim, DecisionReason.None()), TestContext.Current.CancellationToken));
    }

    [Then(@"^le contrat proposé de ([a-z-]+) reste à relire$")]
    public async Task TheProposedContractIsStillPending(string flowName) => Assert.Equal(Decision.Pending, (await Listed(flowName))!.State);

    [Then(@"^le contrat proposé de ([a-z-]+) est listé avec ses (\d+) opérations et « ([^»]+) »$")]
    public async Task TheProposedContractIsListed(string flowName, int count, string label)
    {
        var listed = await Listed(flowName);
        Assert.True(listed is not null, "the team space lists no proposed contract of " + flowName);
        Assert.Equal(flowName, listed.Flow);
        Assert.Equal(count, listed.Operations);
        Assert.Equal(label, French.Required("ui.overview.proposedContracts.proposedOn", Day(listed.ProposedAt), Hour(listed.ProposedAt)));
    }

    [Then(@"^Inès peut le relire en entier$")]
    public async Task InesCanReadItWhole()
    {
        var whole = await foundry.Retrieve.HandleAsync(new RetrieveProposedContractQuery(team, ProposedId(flow!)), TestContext.Current.CancellationToken);
        Assert.Equal(flow, whole.Flow);
        Assert.Equal(clockAtProposal, whole.ProposedAt);
        Assert.Equal(Decision.Pending, whole.State);
        Assert.Equal(operations.Order(StringComparer.Ordinal),
            whole.Operations.Select(operation => operation.Method + " " + operation.Path).Order(StringComparer.Ordinal));
        Assert.Equal(preview!.Contract.Operations.Sum(operation => operation.Fields.Count), whole.Operations.Sum(operation => operation.Fields.Count));
        Assert.Equal(preview.Contract.Document, whole.Document);
    }

    [Then(@"^(\w+) et (\w+) sont décrits avec leur type (texte)$")]
    public void TheFieldsAreDescribedWithTheirType(string first, string second, string type)
    {
        Assert.NotNull(reread);
        foreach (var name in new[] { first, second })
        {
            var described = reread.Operations.SelectMany(operation => operation.Fields).Where(field => IsNamed(field, name)).ToList();
            Assert.True(described.Count > 0, "no field « " + name + " » in " + reread);
            Assert.All(described, field => Assert.Equal([Types[type]], field.Types));
        }
    }

    [Then(@"^ni « ([^»]+) » ni « ([^»]+) » n'y figurent$")]
    public void NeitherValueIsThere(string first, string second)
    {
        Assert.NotNull(reread);
        Assert.NotEmpty(reread.Operations);
        string text = reread + "\n" + reread.Document;
        Assert.DoesNotContain(first, text, StringComparison.Ordinal);
        Assert.DoesNotContain(second, text, StringComparison.Ordinal);
    }

    [Then(@"^l'espace d'équipe montre « ([^»]+) » sur la proposition de ([a-z-]+)$")]
    public async Task TheTeamSpaceShows(string label, string flowName) =>
        Assert.Equal(label, await Listed(flowName) is { } listed ? Label(listed) : "(no proposed contract of " + flowName + " listed)");

    [Then(@"^le journal des décisions de ([a-z-]+) garde (l'acceptation|le rejet) d'Inès du " + Date + " à " + Time + " sur la proposition de ([a-z-]+)$")]
    public async Task TheDecisionJournalKeeps(string teamSpace, string decision, string date, string time, string flowName)
    {
        Assert.Equal(team, new TeamSpaceId(teamSpace));
        var entry = Assert.Single((await new ListDecisionsUseCase(journal, proposals, Contributor.OfTheTeam).HandleAsync(ListDecisionsQuery.On(team, new ProposalId(ProposedId(flowName))), TestContext.Current.CancellationToken)).Entries);
        Assert.Equal(Verdicts[decision], entry.Decision);
        Assert.Equal(Ines, entry.Reviewer);
        Assert.Equal(At(date, time), entry.DecidedAt);
        Assert.Equal(new ReviewItemKey(EveryOperation, new ItemName(flowName + ".openapi.yaml")), entry.Item);
    }

    [Then(@"^le flux ([a-z-]+) reste sans contrat$")]
    public async Task TheFlowStaysWithoutContract(string flowName)
    {
        var bindings = await foundry.BindFlows.BindAsync(team, TestContext.Current.CancellationToken);
        Assert.Contains(bindings.Unmatched, unmatched => unmatched.Service == flowName);
        Assert.DoesNotContain(bindings.Apis.SelectMany(api => api.Flows), bound => bound.Service == flowName);
    }

    /// <summary>The traffic of that flow received by the team space, and each of its paths confirmed as its own pattern.</summary>
    private async Task Receive(string flowName, string teamSpace, RecordedTraffic session)
    {
        team = new TeamSpaceId(teamSpace);
        flow = flowName;
        traffic.Append(team, session.Received(traffic.GetUtcNow()));
        foreach (var path in operations.Select(operation => operation[(operation.IndexOf(' ', StringComparison.Ordinal) + 1)..]).Distinct())
        {
            await foundry.Confirm.HandleAsync(new ConfirmPathPatternCommand(team, new PathPatternId(path), InesDecides), TestContext.Current.CancellationToken);
        }
    }

    /// <summary>
    /// The contract of the flow proposed by the preview, kept: the preview names it by the digest of its document, which is its
    /// id (the brief's ProposedContractId).
    /// </summary>
    private async Task Propose()
    {
        clockAtProposal = clock.Now();
        preview = await foundry.Preview.PreviewAsync(new PreviewTrafficContractQuery(team, flow!), TestContext.Current.CancellationToken);
        Assert.Equal(operations.Count, preview.Contract.Operations.Count);
        Assert.True(preview.Checks.Deliverable, "the checks of E1.10 block the proposed contract: " + preview.Checks);
    }

    /// <summary>The id of the contract proposed for that flow: the digest of the preview that proposed it.</summary>
    private string ProposedId(string flowName)
    {
        Assert.Equal(flow, flowName);
        return preview!.Digest;
    }

    /// <summary>The proposed contract of that id as the team space lists it, if it does.</summary>
    private async Task<ProposedContractSummary?> Listed(string flowName)
    {
        var id = ProposedId(flowName);
        return (await foundry.List.HandleAsync(new ListProposedContractsQuery(team), TestContext.Current.CancellationToken)).Contracts.SingleOrDefault(contract => contract.Id == id);
    }

    /// <summary>The state of a proposed contract as the team space shows it.</summary>
    private static string Label(ProposedContractSummary listed) => listed.State switch
    {
        Decision.Accepted => French.Required("ui.overview.proposedContracts.acceptedBy", listed.DecidedBy!, Day(listed.DecidedAt!.Value), Hour(listed.DecidedAt.Value)),
        Decision.Rejected => French.Required("ui.overview.proposedContracts.rejectedBy", listed.DecidedBy!, Day(listed.DecidedAt!.Value), Hour(listed.DecidedAt.Value)),
        _ => French.Required("ui.overview.proposedContracts.pending"),
    };

    /// <summary>A field and its text value in a body of the session, as OTLP JSON writes a body: in a string, quotes escaped.</summary>
    private static string Carried(string field, string value) => "\\\"" + field + "\\\":\\\"" + value + "\\\"";

    private static bool IsNamed(ProposedFieldView field, string name) =>
        field.Path == name || field.Path.EndsWith("." + name, StringComparison.Ordinal);

    private static DateTimeOffset At(string date, string time) =>
        DateTimeOffset.Parse(date + "T" + time + ":00Z", CultureInfo.InvariantCulture);

    private static string Day(DateTimeOffset instant) => instant.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Hour(DateTimeOffset instant) => instant.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>
    /// One start of Foundry: every use case of the scenarios, built as the composition root builds them, over the traffic,
    /// pattern decisions, decisions and proposed contracts this scenario keeps.
    /// </summary>
    private Foundry Start()
    {
        var design = new TrafficDesign(traffic, sources, contractReader, patterns);
        return new Foundry(
            design.Confirm,
            new PreviewTrafficContractUseCase(design.Consolidate, checks, proposedContracts, clock, SignedInUser.MemberOf(team.Value)),
            new ListProposedContractsUseCase(proposedContracts, Contributor.OfTheTeam),
            new RetrieveProposedContractUseCase(proposedContracts, Contributor.OfTheTeam),
            new AcceptProposedContractUseCase(proposedContracts, journal, clock, SignedInUser.MemberOf(team.Value)),
            new RejectProposedContractUseCase(proposedContracts, journal, clock, SignedInUser.MemberOf(team.Value)),
            design.BindFlows);
    }

    private sealed record Foundry(
        ConfirmPathPatternUseCase Confirm,
        PreviewTrafficContractUseCase Preview,
        ListProposedContractsUseCase List,
        RetrieveProposedContractUseCase Retrieve,
        AcceptProposedContractUseCase Accept,
        RejectProposedContractUseCase Reject,
        BindTrafficFlowsUseCase BindFlows);
}
