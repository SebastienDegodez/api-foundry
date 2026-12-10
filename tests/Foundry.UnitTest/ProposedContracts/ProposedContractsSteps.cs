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
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamSpace;
using Foundry.Infrastructure.GeneratedDocuments;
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
    private TrafficContractPreview? proposed;
    private DateTimeOffset clockAtProposal;
    private ProposedContractViewModel? reread;

    public ProposedContractsSteps()
    {
        foundry = Start();
    }

    [Given(@"^le flux (payment-webhooks) de ([a-z-]+), sans contrat, avec (\d+) appels de recette sur (\d+) opérations : (.+)$")]
    public void TheRecordedFlowWithOperations(string flowName, string teamSpace, int calls, int count, string listed)
    {
        var session = RecordedTraffic.Of(flowName);
        Assert.Equal(calls, session.Count);
        operations = [.. listed.Split(['«', '»'], StringSplitOptions.TrimEntries).Where((_, index) => index % 2 == 1)];
        Assert.Equal(count, operations.Count);
        Assert.Equal(operations.Order(StringComparer.Ordinal), session.Operations().Order(StringComparer.Ordinal));
        Receive(flowName, teamSpace, session);
    }

    [Given(@"^le flux (payment-webhooks) de ([a-z-]+), sans contrat, dont les appels portent (\w+) « ([^»]+) » et (\w+) « ([^»]+) »$")]
    public void TheRecordedFlowCarrying(string flowName, string teamSpace, string firstField, string firstValue, string secondField, string secondValue)
    {
        var session = RecordedTraffic.Of(flowName);
        Assert.Contains(Carried(firstField, firstValue), session.Text, StringComparison.Ordinal);
        Assert.Contains(Carried(secondField, secondValue), session.Text, StringComparison.Ordinal);
        operations = session.Operations();
        Receive(flowName, teamSpace, session);
    }

    [Given(@"^son contrat proposé enregistré le " + Date + " à " + Time + "(?:, en attente de relecture)?$")]
    public void ItsContractIsProposed(string date, string time)
    {
        clock.Set(At(date, time));
        Propose();
    }

    [Given(@"^le contrat proposé du flux ([a-z-]+) en attente de relecture$")]
    public void TheProposedContractOfTheFlow(string flowName)
    {
        var session = RecordedTraffic.Of(flowName);
        operations = session.Operations();
        Receive(flowName, team.Value, session);
        Propose();
    }

    [When(@"^Inès ouvre son espace d'équipe le " + AnyDate + ", après un redéploiement de Foundry$")]
    public void InesOpensHerTeamSpaceAfterARedeployment() => foundry = Start();

    [When(@"^Inès relit le contrat proposé de ([a-z-]+) dans son espace d'équipe le " + AnyDate + "$")]
    public void InesReadsTheProposedContract(string flowName) =>
        reread = foundry.Retrieve.Handle(new RetrieveProposedContractQuery(team, ProposedId(flowName)));

    [When(@"^Inès l'accepte le " + Date + " à " + Time + "$")]
    public void InesAccepts(string date, string time)
    {
        clock.Set(At(date, time));
        foundry.Accept.Handle(new AcceptProposedContractCommand(team, ProposedId(flow!), Ines));
    }

    [When(@"^Inès le rejette le " + Date + " à " + Time + "$")]
    public void InesRejects(string date, string time)
    {
        clock.Set(At(date, time));
        foundry.Reject.Handle(new RejectProposedContractCommand(team, ProposedId(flow!), Ines, DecisionReason.None()));
    }

    [Then(@"^le contrat proposé de ([a-z-]+) est listé avec ses (\d+) opérations et « ([^»]+) »$")]
    public void TheProposedContractIsListed(string flowName, int count, string label)
    {
        var listed = Listed(flowName);
        Assert.True(listed is not null, "the team space lists no proposed contract of " + flowName);
        Assert.Equal(flowName, listed.Flow);
        Assert.Equal(count, listed.Operations);
        Assert.Equal(label, French.Required("ui.overview.proposedContracts.proposedOn", Day(listed.ProposedAt), Hour(listed.ProposedAt)));
    }

    [Then(@"^Inès peut le relire en entier$")]
    public void InesCanReadItWhole()
    {
        var whole = foundry.Retrieve.Handle(new RetrieveProposedContractQuery(team, ProposedId(flow!)));
        Assert.Equal(flow, whole.Flow);
        Assert.Equal(clockAtProposal, whole.ProposedAt);
        Assert.Equal(Decision.Pending, whole.State);
        Assert.Equal(operations.Order(StringComparer.Ordinal),
            whole.Operations.Select(operation => operation.Method + " " + operation.Path).Order(StringComparer.Ordinal));
        Assert.Equal(proposed!.Contract.Operations.Sum(operation => operation.Fields.Count), whole.Operations.Sum(operation => operation.Fields.Count));
        Assert.Equal(proposed.Contract.Document, whole.Document);
    }

    [Then(@"^(\w+) et (\w+) sont décrits avec leur type (texte)$")]
    public void TheFieldsAreDescribedWithTheirType(string first, string second, string type)
    {
        Assert.NotNull(reread);
        foreach (var name in new[] { first, second })
        {
            var described = reread.Operations.SelectMany(operation => operation.Fields).Where(field => Names(field, name)).ToList();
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
    public void TheTeamSpaceShows(string label, string flowName) =>
        Assert.Equal(label, Listed(flowName) is { } listed ? Label(listed) : "(no proposed contract of " + flowName + " listed)");

    [Then(@"^le journal des décisions de ([a-z-]+) garde (l'acceptation|le rejet) d'Inès du " + Date + " à " + Time + " sur la proposition de ([a-z-]+)$")]
    public void TheDecisionJournalKeeps(string teamSpace, string decision, string date, string time, string flowName)
    {
        Assert.Equal(team, new TeamSpaceId(teamSpace));
        var entry = Assert.Single(new ListDecisionsUseCase(journal, proposals).Handle(ListDecisionsQuery.On(team, new ProposalId(ProposedId(flowName)))).Entries);
        Assert.Equal(Verdicts[decision], entry.Decision);
        Assert.Equal(Ines, entry.Reviewer);
        Assert.Equal(At(date, time), entry.DecidedAt);
    }

    [Then(@"^le flux ([a-z-]+) reste sans contrat$")]
    public void TheFlowStaysWithoutContract(string flowName)
    {
        var bindings = foundry.BindFlows.Bind(team);
        Assert.Contains(bindings.Unmatched, unmatched => unmatched.Service == flowName);
        Assert.DoesNotContain(bindings.Apis.SelectMany(api => api.Flows), bound => bound.Service == flowName);
    }

    /// <summary>The traffic of that flow received by the team space, and each of its paths confirmed as its own pattern.</summary>
    private void Receive(string flowName, string teamSpace, RecordedTraffic session)
    {
        team = new TeamSpaceId(teamSpace);
        flow = flowName;
        traffic.Append(team, session.Received(traffic.GetUtcNow()));
        foreach (var path in operations.Select(operation => operation[(operation.IndexOf(' ', StringComparison.Ordinal) + 1)..]).Distinct())
        {
            foundry.Confirm.Handle(new ConfirmPathPatternCommand(team, path, InesDecides));
        }
    }

    /// <summary>
    /// The contract of the flow proposed by the preview, kept: the preview names it by the digest of its document, which is its
    /// id (the brief's ProposedContractId).
    /// </summary>
    private void Propose()
    {
        clockAtProposal = clock.Now();
        proposed = foundry.Preview.Preview(new PreviewTrafficContractQuery(team, flow!));
        Assert.Equal(operations.Count, proposed.Contract.Operations.Count);
        Assert.True(proposed.Checks.Deliverable, "the checks of E1.10 block the proposed contract: " + proposed.Checks);
    }

    /// <summary>The id of the contract proposed for that flow: the digest of the preview that proposed it.</summary>
    private string ProposedId(string flowName)
    {
        Assert.Equal(flow, flowName);
        return proposed!.Digest;
    }

    /// <summary>The proposed contract of that id as the team space lists it, if it does.</summary>
    private ProposedContractSummary? Listed(string flowName)
    {
        var id = ProposedId(flowName);
        return foundry.List.Handle(new ListProposedContractsQuery(team)).Contracts.SingleOrDefault(contract => contract.Id == id);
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

    private static bool Names(ProposedFieldView field, string name) =>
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
        var observedExchanges = new ListObservedExchangesUseCase(traffic, traffic, traffic);
        var teamContracts = new ListTeamContractsUseCase(
            new ApiOwnership(sources, new IdentifyRepositoryOwnerUseCase(sources)),
            sources,
            new RetrieveDeclaredContractFilesUseCase(sources),
            new RepositoryDeclaration(sources),
            sources,
            sources);
        var pathPatterns = new PathPatterns(teamContracts, contractReader, observedExchanges, new RetrieveTeamDictionariesUseCase(patterns), patterns);
        var flows = new TrafficFlows(teamContracts, contractReader, sources, new RetrieveTrafficMappingsUseCase(new NoTrafficMappings()));
        var consolidate = new ConsolidateTrafficContractUseCase(flows, observedExchanges, pathPatterns, new YamlGeneratedDocuments());
        return new Foundry(
            new ConfirmPathPatternUseCase(new ListPathPatternsUseCase(pathPatterns), patterns, patterns),
            new PreviewTrafficContractUseCase(consolidate, checks, proposedContracts, clock),
            new ListProposedContractsUseCase(proposedContracts),
            new RetrieveProposedContractUseCase(proposedContracts),
            new AcceptProposedContractUseCase(proposedContracts, journal, clock),
            new RejectProposedContractUseCase(proposedContracts, journal, clock),
            new BindTrafficFlowsUseCase(flows, observedExchanges));
    }

    private sealed record Foundry(
        ConfirmPathPatternUseCase Confirm,
        PreviewTrafficContractUseCase Preview,
        ListProposedContractsUseCase List,
        RetrieveProposedContractUseCase Retrieve,
        AcceptProposedContractUseCase Accept,
        RejectProposedContractUseCase Reject,
        BindTrafficFlowsUseCase BindFlows);

    /// <summary>A team without <c>.foundry/mappings.yaml</c>: every flow is bound by its service name or a label, or unmatched.</summary>
    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => new([]);
    }
}
