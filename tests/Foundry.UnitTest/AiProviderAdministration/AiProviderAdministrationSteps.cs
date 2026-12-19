// Bindings of ai-provider-administration.feature: the instance enables Copilot CLI for every team space and the
// OpenAI-compatible endpoint for payments-team only, both simulated at the AI engine port (SimulatedAiEngine); each team
// space names its AI in an in-memory team folder; Nadia reads the providers (ListAiProvidersUseCase) and the usage of the
// last thirty days (ListAiUsageUseCase) from an in-memory journal; a member reads the engines of their space
// (ListAiEnginesUseCase) and generates through ProposeContractExamplesUseCase. Scenario names start with their number (S1_…S6_).
using Foundry.Application.TeamSpace;
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Infrastructure.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Application.Shared;
using Foundry.UnitTest.AiGapFilling;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.AiProviderAdministration;

[Binding]
public sealed class AiProviderAdministrationSteps
{
    private const string Proposal = "ai-provider-administration-1";
    private const string Price = "request.body.price";
    private static readonly TeamSpaceId Claims = new("claims-team");

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryTeamAiChoices aiChoices = new();
    private readonly SimulatedAiEngine engine = new();
    private readonly InMemoryAiUsageJournal journal = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly AiGeneration generateExamples;
    private readonly TeamAiChoices teamAiChoices;

    private RestContract? contract;
    private TeamSpaceId? teamSpace;
    private AiProvidersViewModel? providers;
    private AiEnginesViewModel? engines;
    private ProposalReviewViewModel? review;
    private AiUsageViewModel? usage;
    private Exception? refusal;

    public AiProviderAdministrationSteps()
    {
        var settings = new TeamSpaceSettings(new InMemoryTeamFolder(), aiChoices);
        generateExamples = new GenerateExamplesBuilder(teamFolder, contractReader)
            .WithAi(new TeamAiChoices(settings), engine, journal)
            .Build();
        teamAiChoices = new TeamAiChoices(settings);
    }

    [Given(@"^l'instance active Copilot CLI avec le modèle « ([^»]+) » pour tous les espaces$")]
    public void TheInstanceEnablesCopilotCliForEverySpace(string model) =>
        engine.Enable(new AiProvider("copilot-cli"), model, EnabledSpaces.Every());

    [Given(@"^l'instance active l'endpoint compatible OpenAI avec le modèle « ([^»]+) » pour ([a-z-]+) seulement$")]
    public void TheInstanceEnablesTheOpenAiEndpointForOneSpace(string model, string space) =>
        engine.Enable(new AiProvider("openai"), model, EnabledSpaces.Only([new TeamSpaceId(space)]));

    [Given(@"^l'API Pastry 2.0 dont le « price » de « ([^»]+) » n'a ni exemple, ni maximum, ni dictionnaire$")]
    public void ApiPastryWhosePriceHasNoExampleNoMaximumNoDictionary(string operation)
    {
        AiContracts.Operation(operation);
        contract = AiContracts.PastryWithAPriceWithoutMaximum();
        contractReader.Prepare(AiContracts.Document(contract).Name, contract);
    }

    [Given(@"^chaque fournisseur propose ([\d.]+) pour « ([^»]+) »$")]
    public void EveryProviderProposes(string value, string field) => engine.Proposes(field, value);

    [Given(@"^l'espace ([a-z-]+) a la graine (\d+) et choisit l'IA « ([^»]+) »$")]
    public void TheSpaceChoosesTheAi(string space, string seed, string provider)
    {
        teamSpace = new TeamSpaceId(space);
        teamFolder.Configure(teamSpace, seed);
        aiChoices.Choose(teamSpace, new AiProvider(provider));
    }

    [Given(@"^le fournisseur « ([^»]+) » ne répond pas$")]
    public void TheProviderDoesNotAnswer(string provider) => engine.Silences(new AiProvider(provider));

    [Given(@"^le journal de ([a-z-]+) ne peut rien garder$")]
    public void TheJournalOfTheSpaceKeepsNothing(string space) => journal.Refuses(new TeamSpaceId(space));

    [When(@"Nadia consulte les fournisseurs IA")]
    public void NadiaReadsTheProviders() => providers = new ListAiProvidersUseCase(engine, SignedInUser.Administrator()).List();

    [When(@"^un membre de ([a-z-]+) consulte les fournisseurs IA$")]
    public void AMemberReadsTheProviders(string space) =>
        refusal = Record.Exception(() => new ListAiProvidersUseCase(engine, SignedInUser.MemberOf(space)).List());

    [When(@"^un membre de ([a-z-]+) consulte l'usage des 30 derniers jours$")]
    public async Task AMemberReadsTheUsage(string space) =>
        refusal = await Record.ExceptionAsync(async () =>
            await new ListAiUsageUseCase(journal, SignedInUser.MemberOf(space)).ListAsync(new ListAiUsageQuery(InMemoryAiUsageJournal.Start.AddDays(-30)), TestContext.Current.CancellationToken));

    [When(@"^un membre de ([a-z-]+) ouvre les moteurs de ([a-z-]+)$")]
    public async Task AMemberOpensTheEnginesOf(string space, string other) =>
        refusal = await Record.ExceptionAsync(() =>
            new ListAiEnginesUseCase(engine, teamAiChoices, SignedInUser.MemberOf(space)).ListAsync(new TeamSpaceId(other), TestContext.Current.CancellationToken));

    [Then(@"il est refusé car il n'administre pas l'instance")]
    public void TheMemberIsRefusedAsNoAdministrator() => Assert.IsType<NotAnAdministratorException>(refusal);

    [Then(@"^il est refusé car il n'est pas membre de ([a-z-]+)$")]
    public void TheMemberIsRefusedAsNoMemberOf(string space) =>
        Assert.Equal(space, Assert.IsType<NotATeamSpaceMemberException>(refusal).TeamSpace);

    [When(@"^un membre de ([a-z-]+) génère les exemples de son espace$")]
    public async Task AMemberGenerates(string space)
    {
        teamSpace = new TeamSpaceId(space);
        await generateExamples.HandleAsync(new GenerateExamplesQuery(Proposal, teamSpace, AiContracts.Document(contract!)), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        review = await new RetrieveProposalUseCase(proposals).HandleAsync(new RetrieveProposalQuery(new ProposalId(Proposal), teamSpace), TestContext.Current.CancellationToken);
    }

    [When(@"^un membre de ([a-z-]+) ouvre les moteurs$")]
    public async Task AMemberOpensTheEngines(string space) =>
        engines = await new ListAiEnginesUseCase(engine, teamAiChoices, SignedInUser.MemberOf(space)).ListAsync(new TeamSpaceId(space), TestContext.Current.CancellationToken);

    [When(@"Nadia consulte l'usage des 30 derniers jours")]
    public async Task NadiaReadsTheUsage() =>
        usage = await new ListAiUsageUseCase(journal, SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(InMemoryAiUsageJournal.Start.AddDays(-30)), TestContext.Current.CancellationToken);

    [Then(@"^« ([^»]+) » est activé pour tous les espaces$")]
    public void TheProviderIsEnabledForEverySpace(string provider) =>
        Assert.True(Enabled(provider).Spaces.IsEvery(), provider + " : " + string.Join(", ", Enabled(provider).Spaces.Named));

    [Then(@"^« ([^»]+) » est activé pour « ([^»]+) » seulement$")]
    public void TheProviderIsEnabledForOneSpaceOnly(string provider, string space)
    {
        var spaces = Enabled(provider).Spaces;
        Assert.False(spaces.IsEvery(), provider + " est activé pour tous les espaces");
        Assert.Equal([new TeamSpaceId(space)], spaces.Named);
    }

    [Then(@"^un membre de ([a-z-]+) peut choisir « ([^»]+) »$")]
    public async Task AMemberMayChoose(string space, string provider)
    {
        await AMemberOpensTheEngines(space);
        Assert.True(Offered().Contains(provider), space + " : " + string.Join(", ", Offered()));
    }

    [Then(@"aucun fournisseur IA n'est appelé")]
    public void NoProviderIsCalled() => Assert.Empty(engine.Questions());

    [Then(@"^la génération reste complète : « price » = ([\d.]+), d'origine « ([^»]+) »$")]
    public void TheGenerationStaysComplete(string value, string origin)
    {
        var price = review!.Items
            .Where(item => item.Key.Operation == AiContracts.CreatePastry)
            .SelectMany(item => item.Values)
            .FirstOrDefault(traced => traced.Path == Price)
            ?? throw new Xunit.Sdk.XunitException("aucune valeur en " + Price + " : " + review.Items);
        Assert.Equal(value, price.Value());
        Assert.Equal(origin, price.Origin());
    }

    [Then(@"^([a-z-]+) ne voit aucun moteur choisi$")]
    public async Task TheSpaceSeesNoChosenEngine(string space)
    {
        await AMemberOpensTheEngines(space);
        Assert.Null(engines!.Chosen);
    }

    [Then(@"^il voit les moteurs « ([^»]+) »$")]
    public void HeSeesTheEngines(string expected) => Assert.Equal(expected.Split(", "), Offered());

    [Then(@"^l'usage compte (\d+) appels? pour « ([^»]+) »$")]
    public void TheUsageCountsTheCalls(long calls, string provider) =>
        Assert.Equal([new ProviderCalls(new AiProvider(provider), calls)], usage!.Providers);

    [Then(@"^le dernier appel est celui de ([a-z-]+), au modèle « ([^»]+) », au skill « ([^»]+) », au score « ([^»]+) »$")]
    public void TheLatestCallIs(string space, string model, string skill, string score)
    {
        var latest = Latest();
        Assert.Equal(new TeamSpaceId(space), latest.TeamSpaceId);
        Assert.Equal(model, latest.Call.Model);
        Assert.Equal(skill, latest.Call.Skill);
        Assert.Equal(score, latest.Call.Score.Text());
    }

    [Then(@"^l'entrée de cet appel est « ([^»]+) », sans aucune valeur$")]
    public void TheInputOfThatCallIs(string input)
    {
        Assert.Equal(input, Latest().Call.Input);
        Assert.DoesNotContain("12.50", Latest().Call.Input, StringComparison.Ordinal);
    }

    [Then(@"^le journal de ([a-z-]+) ne tient aucun appel$")]
    public void TheJournalOfTheSpaceHoldsNoCall(string space)
    {
        Assert.Empty(journal.Calls(new TeamSpaceId(space)));
        Assert.True(usage!.Latest.All(entry => !entry.TeamSpaceId.Equals(Claims)));
    }

    private EnabledEngine Enabled(string provider) =>
        providers!.Engines.FirstOrDefault(candidate => candidate.Provider.Identifier == provider)
        ?? throw new Xunit.Sdk.XunitException(provider + " n'est pas activé : " + providers);

    private List<string> Offered() => [.. engines!.Engines.Select(candidate => candidate.Provider.Identifier)];

    private AiCallEntry Latest()
    {
        Assert.False(usage!.Latest.Count == 0, "aucun appel journalisé");
        return usage.Latest[0];
    }
}
