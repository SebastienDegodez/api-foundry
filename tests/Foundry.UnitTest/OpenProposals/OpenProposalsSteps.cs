// Bindings of open-proposals.feature: the scenarios enter through the query SummarizeOpenProposals of Proposal and
// decision, with an in-memory proposal store. A proposal is named by its API and version (« API Pastry 2.0 »); its
// examples are items of one operation, each tracing the same number of values.
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.OpenProposals;

[Binding]
public sealed class OpenProposalsSteps
{
    private static readonly OperationKey Operation = new("GET /orders/{id}");

    private readonly InMemoryProposalRepository proposals = new();
    private readonly SubmitProposalUseCase submitProposal;
    private readonly AcceptItemUseCase acceptItem;
    private readonly ApproveProposalUseCase approveProposal;
    private readonly SummarizeOpenProposalsUseCase summarize;

    private OpenProposalsSummaryViewModel? summary;

    public OpenProposalsSteps()
    {
        submitProposal = new SubmitProposalUseCase(proposals);
        acceptItem = new AcceptItemUseCase(proposals, proposals, new InMemoryDecisionJournal(), new FixedDecisionClock());
        approveProposal = new ApproveProposalUseCase(proposals, proposals,
            DeliveryGates.Gate(new LineRejectionFilter(), new ScriptedDeliveryChecks()), DeliveryGates.Sources(new LineRejectionFilter(), new ScriptedDeliveryChecks()));
        summarize = new SummarizeOpenProposalsUseCase(proposals);
    }

    // S1_Claire voit les exemples en attente de toutes les propositions ouvertes de son espace
    [Given(@"^l'espace « ([^»]+) » tient la proposition ouverte « ([^»]+) » de (\d+) exemples à (\d+) valeurs dont (\d+) accepté$")]
    public void AnOpenProposalWithAcceptedExamples(string space, string proposal, int examples, int values, int accepted)
    {
        Submit(space, proposal, examples, values);
        foreach (var index in Enumerable.Range(0, accepted))
        {
            Accept(space, proposal, index);
        }
    }

    [Given(@"^l'espace « ([^»]+) » tient la proposition ouverte « ([^»]+) » de (\d+) exemples à (\d+) valeurs$")]
    public void AnOpenProposal(string space, string proposal, int examples, int values) => Submit(space, proposal, examples, values);

    [Given(@"^l'espace « ([^»]+) » tient la proposition ouverte « ([^»]+) » de (\d+) exemples à (\d+) valeurs dont (\d+) par l'IA$")]
    public void AnOpenProposalWithAiValues(string space, string proposal, int examples, int values, int byAi) =>
        Submit(space, proposal, examples, values, byAi);

    [Given(@"^l'espace « ([^»]+) » tient la proposition approuvée « ([^»]+) » de (\d+) exemples à (\d+) valeurs dont (\d+) par l'IA$")]
    public void AnApprovedProposalWithAiValues(string space, string proposal, int examples, int values, int byAi)
    {
        Submit(space, proposal, examples, values, byAi);
        Approve(space, proposal, examples);
    }

    [Given(@"^l'espace « ([^»]+) » tient la proposition approuvée « ([^»]+) » de (\d+) exemples à (\d+) valeurs$")]
    public void AnApprovedProposal(string space, string proposal, int examples, int values)
    {
        Submit(space, proposal, examples, values);
        Approve(space, proposal, examples);
    }

    [When(@"^Claire ouvre la vue d'ensemble de l'espace « ([^»]+) »$")]
    public void ClaireOpensTheOverviewOf(string space) =>
        summary = summarize.Handle(new SummarizeOpenProposalsQuery(new TeamSpaceId(space)));

    [Then(@"^la vue d'ensemble compte (\d+) exemples à revoir dans (\d+) propositions ouvertes$")]
    public void TheOverviewCounts(int pending, int open)
    {
        Assert.NotNull(summary);
        Assert.Equal(pending, summary.PendingItems);
        Assert.Equal(open, summary.OpenProposals);
    }

    [Then(@"^elle compte (\d+) valeurs posées dans ces propositions$")]
    public void ItCountsTheValues(int values)
    {
        Assert.NotNull(summary);
        Assert.Equal(values, summary.Values);
    }

    [Then(@"^elle compte (\d+) valeurs posées par l'IA$")]
    public void ItCountsTheAiValues(int aiValues)
    {
        Assert.NotNull(summary);
        Assert.Equal(aiValues, summary.AiValues);
    }

    private void Approve(string space, string proposal, int examples)
    {
        foreach (var index in Enumerable.Range(0, examples))
        {
            Accept(space, proposal, index);
        }

        approveProposal.Handle(new ApproveProposalCommand(ProposalOf(proposal), new TeamSpaceId(space)));
    }

    private void Submit(string space, string proposal, int examples, int values, int byAi = 0)
    {
        var version = proposal[(proposal.LastIndexOf(' ') + 1)..];
        var api = proposal[..proposal.LastIndexOf(' ')];
        var stem = ProposalOf(proposal).Value;
        submitProposal.Handle(new SubmitProposalCommand(stem, new TeamSpaceId(space), api, version, stem,
            [new SubmittedFile("examples/" + stem + ".examples.yaml",
                string.Join("\n", Enumerable.Range(0, examples).Select(index => LineRejectionFilter.Line(Key(index)))))],
            [.. Enumerable.Range(0, examples).Select(index => new ReviewItemDraft(Operation, Name(index), "nominal", null,
                Values(values, byAi), []))]));
    }

    private void Accept(string space, string proposal, int index) =>
        acceptItem.Handle(new AcceptItemCommand(ProposalOf(proposal), new TeamSpaceId(space), Key(index), new Reviewer("Claire")));

    private static ValueList<ValueDraft> Values(int count, int byAi) =>
        [.. Enumerable.Range(0, count).Select(index => new ValueDraft("response.body.field" + index, "\"value\"",
            index < byAi ? "ai openai gpt-4o-mini" : "generators.format v1"))];

    private static ProposalId ProposalOf(string proposal) => new(proposal.ToLowerInvariant().Replace(' ', '-'));

    private static string Name(int index) => "example " + index;

    private static ReviewItemKey Key(int index) => new(Operation, new ItemName(Name(index)));
}
