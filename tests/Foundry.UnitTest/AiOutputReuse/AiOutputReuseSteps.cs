// Bindings of ai-output-reuse.feature: Lina's team space with an in-memory team folder, AI choice, journal and AI outputs
// (InMemoryAiOutputs), generating through ProposeContractExamplesUseCase with the AI simulated at its port (SimulatedAiEngine), and
// reading each example's values and origins in the proposal review (RetrieveProposalUseCase). Each generation is a proposal
// of its own. Scenario names start with their number (S1_…S7_).
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.AiGapFilling;
using Foundry.UnitTest.AiProviderAdministration;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.AiOutputReuse;

[Binding]
public sealed class AiOutputReuseSteps : ITeamSkillFilesGateway
{
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryTeamAiChoices aiChoices = new();
    private readonly SimulatedAiEngine engine = new();
    private readonly InMemoryAiUsageJournal journal = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly ProposeContractExamplesUseCase generateExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private List<SkillReading> skills = [];
    private TeamSpaceId? teamSpace;
    private RestContract? contract;
    private ProposalReviewViewModel? review;
    private int generations;

    public AiOutputReuseSteps()
    {
        generateExamples = new GenerateExamplesBuilder(teamFolder, contractReader)
            .WithAi(aiChoices, engine, journal)
            .WithSkills(this)
            .WithOutputs(new InMemoryAiOutputs())
            .Build();
        retrieveProposal = new RetrieveProposalUseCase(proposals);
    }

    /// <summary>The skills of every team space are the ones the steps said.</summary>
    IReadOnlyList<SkillReading> ITeamSkillFilesGateway.SkillsOf(TeamSpaceId teamSpaceId) => skills;

    ValueTask<IReadOnlyList<SkillReading>> ITeamSkillFilesGateway.SkillsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<SkillReading>>(skills);

    [Given(@"^l'espace de Lina, ([a-z-]+), a la graine (\d+) et autorise l'IA « ([^»]+) »$")]
    public void TheSpaceHasTheSeedAndAllowsTheAi(string space, string seed, string provider)
    {
        teamSpace = new TeamSpaceId(space);
        teamFolder.Configure(teamSpace, seed);
        aiChoices.Choose(teamSpace, new AiProvider(provider));
    }

    [Given(@"^l'instance de Lina active Copilot CLI avec le modèle « ([^»]+) »$")]
    public void TheInstanceEnablesCopilotCliWithTheModel(string model) => engine.Enable(new AiProvider("copilot-cli"), model);

    [Given(@"^la Claims API 0.9 où « déclarer un sinistre » envoie un « amount » et « estimer un sinistre » un « motif », sans exemple$")]
    public void ClaimsApiWhoseAmountAndMotiveHaveNoExample() => Prepare(ClaimsAiContracts.Claims(null));

    [Given(@"^le contrat limite désormais « motif » de « estimer un sinistre » à (\d+) caractères$")]
    public void TheContractNowLimitsTheMotive(int length) => Prepare(ClaimsAiContracts.Claims(length));

    [Given(@"^l'IA (?:propose|proposerait désormais) ([\d.]+) pour « amount » et « (.+) » pour « motif »$")]
    public void TheAiProposes(string amount, string motive)
    {
        engine.Proposes("amount", amount);
        engine.Proposes("motif", motive);
    }

    [Given(@"^l'IA « ([^»]+) » ne répond plus$")]
    public void TheAiNoLongerAnswers(string provider) => engine.Silences(new AiProvider(provider));

    [Given(@"^Copilot CLI répond désormais avec le modèle « ([^»]+) »$")]
    public void CopilotCliNowAnswersWithTheModel(string model) => engine.AnswersWith(model);

    [Given(@"^l'équipe de Lina versionne le skill « ([^»]+) » au commit « ([0-9a-f]{40}) » avec « ([^»]+) »$")]
    public void LinasTeamVersionsTheSkill(string name, string commit, string instructions) =>
        skills =
        [
            new SkillReading(
                new SkillSource(new SkillPlace(SkillScope.Team, ".foundry/skills/" + name + "/SKILL.md"), SkillVersion.AtCommit(commit)),
                new SkillContent(new SkillHeading(name, "Ton des sinistres"), instructions)),
        ];

    [Given(@"Lina a généré les exemples de la Claims API 0.9")]
    public async Task LinaGenerated() => await Generate(AiRegeneration.NotRequested);

    [When(@"Lina génère à nouveau sans demander l'IA")]
    public async Task LinaGeneratesAgainWithoutAskingTheAi() => await Generate(AiRegeneration.NotRequested);

    [When(@"Lina génère à nouveau en demandant l'IA")]
    public async Task LinaGeneratesAgainAskingTheAi() => await Generate(AiRegeneration.Requested);

    [Then(@"^la valeur « ([^»]+) » de « ([^»]+) » vaut (.+)$")]
    public void TheExampleSendsTheValue(string field, string operation, string value) =>
        Assert.Equal(value, Value(ClaimsAiContracts.Operation(operation), field).Value());

    [Then(@"^la valeur « ([^»]+) » vient de l'IA « ([^»]+) » au modèle « ([^»]+) »$")]
    public void TheOriginIsTheAiWithItsProviderAndModel(string field, string provider, string model) =>
        Assert.Equal("ai " + provider + " " + model, Value(ClaimsAiContracts.Declare, field).Origin());

    [Then(@"l'IA n'a été appelée qu'une fois")]
    public void TheAiWasCalledOnce()
    {
        Assert.Single(engine.Questions());
        Assert.Single(journal.Calls(teamSpace!));
    }

    [Then(@"l'IA a été appelée deux fois")]
    public void TheAiWasCalledTwice() => Assert.Equal(2, engine.Questions().Count);

    [Then(@"^le journal de ([a-z-]+) trace le dernier appel comme une régénération demandée$")]
    public void TheJournalTracesTheLastCallAsARequestedRegeneration(string space)
    {
        var calls = journal.Calls(new TeamSpaceId(space));
        Assert.Equal([AiCallReason.UnwrittenGaps, AiCallReason.RequestedRegeneration], calls.Select(entry => entry.Call.Reason));
        Assert.Equal(2, engine.Questions().Count);
    }

    [Then(@"^le journal de ([a-z-]+) trace le dernier appel au modèle « ([^»]+) »$")]
    public void TheJournalTracesTheLastCallWithTheModel(string space, string model) =>
        Assert.Equal(model, journal.Calls(new TeamSpaceId(space))[^1].Call.Model);

    [Then(@"^l'IA n'a été redemandée que pour « ([^»]+) » de « ([^»]+) »$")]
    public void TheAiWasAskedAgainOnlyFor(string field, string operation)
    {
        var questions = engine.Questions();
        Assert.Equal(2, questions.Count);
        Assert.Equal(
            [ClaimsAiContracts.Operation(operation).Value + " " + field],
            questions[1].Fields.Select(asked => asked.Operation + " " + asked.Name));
        Assert.Equal(
            [AiCallReason.UnwrittenGaps, AiCallReason.UnwrittenGaps],
            journal.Calls(teamSpace!).Select(entry => entry.Call.Reason));
    }

    private void Prepare(RestContract claims)
    {
        contract = claims;
        contractReader.Prepare(ClaimsAiContracts.Document(contract).Name, contract);
    }

    private async Task Generate(AiRegeneration regeneration)
    {
        generations++;
        var proposal = "ai-output-reuse-" + generations.ToString(CultureInfo.InvariantCulture);
        await generateExamples.HandleAsync(new GenerateExamplesQuery(proposal, teamSpace!, ClaimsAiContracts.Document(contract!), [], regeneration), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        review = await retrieveProposal.HandleAsync(new RetrieveProposalQuery(new ProposalId(proposal), teamSpace!), TestContext.Current.CancellationToken);
    }

    private ValueProvenance Value(OperationKey operation, string field)
    {
        var path = "request.body." + field;
        return review!.Items.Where(item => item.Key.Operation == operation).SelectMany(item => item.Values).FirstOrDefault(traced => traced.Path == path)
            ?? throw new Xunit.Sdk.XunitException("aucune valeur en " + path + " : " + review.Items);
    }
}
