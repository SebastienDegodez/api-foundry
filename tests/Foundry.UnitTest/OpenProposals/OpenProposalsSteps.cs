using Foundry.UnitTest.Authorization;
// Bindings of open-proposals.feature: the scenarios enter through the query SummarizeOpenProposals of Proposal and
// decision, with an in-memory proposal store. A proposal is named by its API and version (« API Pastry 2.0 »); its
// examples are items of one operation, each tracing the same number of values.
using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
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
        submitProposal = new SubmitProposalUseCase(proposals, Contributor.OfTheTeam);
        acceptItem = new AcceptItemUseCase(proposals.ToChange(), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock());
        approveProposal = new ApproveProposalUseCase(proposals.ToChange(), proposals,
            DeliveryGates.Sources(new LineRejectionFilter(), new ScriptedDeliveryChecks()));
        summarize = new SummarizeOpenProposalsUseCase(proposals, Contributor.OfTheTeam);
    }

    // S1_Claire voit les exemples en attente de toutes les propositions ouvertes de son espace
    [Given(@"^l'espace « ([^»]+) » tient la proposition ouverte « ([^»]+) » de (\d+) exemples à (\d+) valeurs dont (\d+) accepté$")]
    public async Task AnOpenProposalWithAcceptedExamples(string space, string proposal, int examples, int values, int accepted)
    {
        await Submit(space, proposal, examples, values);
        foreach (var index in Enumerable.Range(0, accepted))
        {
            await Accept(space, proposal, index);
        }
    }

    [Given(@"^l'espace « ([^»]+) » tient la proposition ouverte « ([^»]+) » de (\d+) exemples à (\d+) valeurs$")]
    public async Task AnOpenProposal(string space, string proposal, int examples, int values) => await Submit(space, proposal, examples, values);

    [Given(@"^l'espace « ([^»]+) » tient la proposition ouverte « ([^»]+) » de (\d+) exemples à (\d+) valeurs dont (\d+) par l'IA$")]
    public async Task AnOpenProposalWithAiValues(string space, string proposal, int examples, int values, int byAi) =>
        await Submit(space, proposal, examples, values, byAi);

    [Given(@"^l'espace « ([^»]+) » tient la proposition approuvée « ([^»]+) » de (\d+) exemples à (\d+) valeurs dont (\d+) par l'IA$")]
    public async Task AnApprovedProposalWithAiValues(string space, string proposal, int examples, int values, int byAi)
    {
        await Submit(space, proposal, examples, values, byAi);
        await Approve(space, proposal, examples);
    }

    [Given(@"^l'espace « ([^»]+) » tient la proposition approuvée « ([^»]+) » de (\d+) exemples à (\d+) valeurs$")]
    public async Task AnApprovedProposal(string space, string proposal, int examples, int values)
    {
        await Submit(space, proposal, examples, values);
        await Approve(space, proposal, examples);
    }

    [When(@"^Claire ouvre la vue d'ensemble de l'espace « ([^»]+) »$")]
    public async Task ClaireOpensTheOverviewOf(string space) =>
        summary = await summarize.HandleAsync(new SummarizeOpenProposalsQuery(new TeamSpaceId(space)), TestContext.Current.CancellationToken);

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

    private async Task Approve(string space, string proposal, int examples)
    {
        foreach (var index in Enumerable.Range(0, examples))
        {
            await Accept(space, proposal, index);
        }

        await approveProposal.HandleAsync(new ApproveProposalCommand(ProposalOf(proposal), new TeamSpaceId(space)), TestContext.Current.CancellationToken);
    }

    private async Task Submit(string space, string proposal, int examples, int values, int byAi = 0)
    {
        var version = proposal[(proposal.LastIndexOf(' ') + 1)..];
        var api = proposal[..proposal.LastIndexOf(' ')];
        var stem = ProposalOf(proposal).Value;
        await submitProposal.HandleAsync(new SubmitProposalCommand(new Foundry.Domain.Proposal.ProposalId(stem), new TeamSpaceId(space), api, version, stem,
            [new SubmittedFile("examples/" + stem + ".examples.yaml",
                string.Join("\n", Enumerable.Range(0, examples).Select(index => LineRejectionFilter.Line(Key(index)))))],
            [.. Enumerable.Range(0, examples).Select(index => new ReviewItemDraft(Operation, Name(index), "nominal", null,
                Values(values, byAi), []))]), TestContext.Current.CancellationToken);
    }

    private async Task Accept(string space, string proposal, int index) =>
        await acceptItem.HandleAsync(new AcceptItemCommand(ProposalOf(proposal), new TeamSpaceId(space), Key(index), new Reviewer("Claire")), TestContext.Current.CancellationToken);

    private static ValueList<ValueDraft> Values(int count, int byAi) =>
        [.. Enumerable.Range(0, count).Select(index => new ValueDraft("response.body.field" + index, "\"value\"",
            index < byAi ? "ai openai gpt-4o-mini" : "generators.format v1"))];

    private static ProposalId ProposalOf(string proposal) => new(proposal.ToLowerInvariant().Replace(' ', '-'));

    private static string Name(int index) => "example " + index;

    private static ReviewItemKey Key(int index) => new(Operation, new ItemName(Name(index)));
}
