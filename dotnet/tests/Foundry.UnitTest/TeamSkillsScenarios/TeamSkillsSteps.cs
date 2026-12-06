// Bindings of team-skills.feature, from scripts/migration/steps2reqnroll.py on TeamSkillsSteps.java: Karim's team space with an
// in-memory team folder, AI choice and skill files (company and team), generating through GenerateExamplesUseCase with the AI
// simulated at its port (SimulatedAiEngine, which records each question, skills included), reading each value's origin in the
// proposal review (RetrieveProposalUseCase), the skills of the space through ListTeamSkillsUseCase and the AI calls in the
// in-memory journal. Scenario names start with their number (S1_…S7_).
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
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

namespace Foundry.UnitTest.TeamSkillsScenarios;

[Binding]
public sealed class TeamSkillsSteps
{
    private const string Proposal = "team-skills-";

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryTeamAiChoices aiChoices = new();
    private readonly InMemoryTeamSkillFiles skillFiles = new();
    private readonly SimulatedAiEngine engine = new();
    private readonly InMemoryAiUsageJournal journal = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly GenerateExamplesUseCase generateExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;
    private readonly ListTeamSkillsUseCase listSkills;

    private TeamSpaceId? teamSpace;
    private RestContract? contract;
    private ProposalReviewViewModel? review;
    private TeamSkillListViewModel? listed;
    private int generations;

    public TeamSkillsSteps()
    {
        generateExamples = new GenerateExamplesUseCase(
            new RetrieveGenerationSettingsUseCase(teamFolder),
            contractReader,
            new EmptyWriter(),
            new SubmitProposalUseCase(proposals),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource(),
            new RetrieveAiChoiceUseCase(aiChoices),
            engine,
            journal,
            new RetrieveTeamSkillsUseCase(skillFiles));
        retrieveProposal = new RetrieveProposalUseCase(proposals);
        listSkills = new ListTeamSkillsUseCase(skillFiles);
    }

    [Given(@"^l'instance active l'IA « ([^»]+) » avec le modèle « ([^»]+) » pour tous les espaces$")]
    public void TheInstanceEnablesTheAi(string provider, string model) => engine.Enable(new AiProvider(provider), model);

    [Given(@"^l'API Order où « ([^»]+) » envoie un « ([^»]+) » et un « ([^»]+) » sans exemple ni dictionnaire$")]
    public void ApiOrderWithTwoTextsWithoutExample(string operation, string first, string second)
    {
        OrderContracts.Operation(operation);
        contract = OrderContracts.OrderWithTwoTextsWithoutExample(first, second);
        contractReader.Prepare(OrderContracts.Document(contract).Name, contract);
    }

    [Given(@"^l'espace ([a-z-]+), graine (\d+), fait combler ses manques par l'IA « ([^»]+) »$")]
    public void TheSpaceUsesTheAi(string space, string seed, string provider)
    {
        teamSpace = new TeamSpaceId(space);
        teamFolder.Configure(teamSpace, seed);
        aiChoices.Choose(teamSpace, new AiProvider(provider));
    }

    [Given(@"^l'espace ([a-z-]+), graine (\d+), n'utilise aucune IA$")]
    public void TheSpaceUsesNoAi(string space, string seed)
    {
        teamSpace = new TeamSpaceId(space);
        teamFolder.Configure(teamSpace, seed);
    }

    [Given(@"^l'entreprise versionne le skill « ([^»]+) » : « ([^»]+) » avec la consigne « ([^»]+) »$")]
    public void TheCompanyVersionsTheSkill(string name, string description, string instructions) =>
        skillFiles.Company(name, description, instructions, SkillVersion.None());

    [Given(@"^l'équipe versionne au commit « ([0-9a-f]+) » le skill « ([^»]+) » : « ([^»]+) » avec la consigne « ([^»]+) »$")]
    public void TheTeamVersionsTheSkillAtTheCommit(string commit, string name, string description, string instructions) =>
        skillFiles.Team(name, description, instructions, SkillVersion.AtCommit(commit));

    [Given(@"^l'équipe versionne le skill « ([^»]+) » : « ([^»]+) » avec la consigne « ([^»]+) »$")]
    public void TheTeamVersionsTheSkill(string name, string description, string instructions) =>
        skillFiles.Team(name, description, instructions, SkillVersion.None());

    [Given(@"^l'équipe versionne le skill « ([^»]+) » sans description$")]
    public void TheTeamVersionsTheSkillWithoutDescription(string name) =>
        skillFiles.Team(name, null, "Toujours des valeurs cassées", SkillVersion.None());

    [Given(@"^la PR #(\d+) change le skill « ([^»]+) » au commit « ([0-9a-f]+) » avec la consigne « ([^»]+) »$")]
    public void ThePullRequestChangesTheSkill(string pullRequest, string name, string commit, string instructions) =>
        skillFiles.Team(name, "Références de paiement", instructions, SkillVersion.AtCommit(commit));

    [Given(@"^l'IA propose ""([^""]+)"" pour « ([^»]+) » en citant le skill « ([^»]+) »$")]
    public void TheAiProposesCitingTheSkill(string value, string field, string skill) =>
        engine.Proposes(field, "\"" + value + "\"", skill);

    [Given(@"Karim a généré les exemples de l'Order API")]
    [When(@"^Karim (?:génère les exemples|relance la génération) de l'Order API$")]
    public void KarimGenerates()
    {
        generations++;
        var proposal = Proposal + generations.ToString(CultureInfo.InvariantCulture);
        generateExamples.Generate(new GenerateExamplesCommand(proposal, teamSpace!, OrderContracts.Document(contract!)));
        review = retrieveProposal.Handle(new RetrieveProposalQuery(new ProposalId(proposal), teamSpace!));
    }

    [When(@"Karim consulte les skills de son espace")]
    public void KarimListsTheSkills() => listed = listSkills.List(teamSpace!);

    [Then(@"^l'exemple de « ([^»]+) » envoie « ([^»]+) » = ""([^""]+)""$")]
    public void TheExampleSends(string operation, string field, string value)
    {
        OrderContracts.Operation(operation);
        Assert.Equal("\"" + value + "\"", Value(field).Value());
    }

    [Then(@"^la valeur de « ([^»]+) » a pour origine « ([^»]+) »$")]
    public void TheOriginIs(string field, string origin) => Assert.Equal(origin, Value(field).Origin());

    [Then(@"^l'IA a reçu le skill « ([^»]+) » avec sa description et sa consigne$")]
    public void TheAiReceivedTheSkill(string name)
    {
        var asked = Asked(name);
        Assert.Equal("Numéros de contrat au format maison", asked.Description);
        Assert.Equal("contractNumber : CT-AAAA-NNNNNN", asked.Instructions);
    }

    [Then(@"^l'IA a reçu la consigne « ([^»]+) » du skill « ([^»]+) »$")]
    public void TheAiReceivedTheInstructions(string instructions, string name) => Assert.Equal(instructions, Asked(name).Instructions);

    [Then(@"^l'IA a reçu les skills « ([^»]+) »$")]
    public void TheAiReceivedTheSkills(string names) =>
        Assert.Equal(names.Split(", "), LastQuestion().Skills.Select(skill => skill.Name));

    [Then(@"^le skill est refusé avec le fichier « ([^»]+) » et la raison « ([^»]+) »$")]
    public void TheSkillIsRefused(string file, string reason) =>
        Assert.Equal([new TeamSkillListViewModel.RefusedSkill("team", file, reason)], listed!.Refused);

    [Then(@"^les skills retenus sont « ([^»]+) »$")]
    public void TheSkillsKeptAre(string names) =>
        Assert.Equal(names.Split(", "), listed!.Skills.Select(skill => skill.Name));

    [Then(@"^aucune consigne envoyée à l'IA ne contient « ([^»]+) »$")]
    public void NoInstructionsSentHold(string secret) =>
        Assert.True(
            engine.Questions().SelectMany(question => question.Skills).All(skill => !(skill.Name + skill.Description + skill.Instructions).Contains(secret, StringComparison.Ordinal)),
            "secret sent: " + string.Join(", ", engine.Questions()));

    [Then(@"^le journal de l'appel IA nomme le skill « ([^»]+) »$")]
    public void TheJournalNamesTheSkill(string skill) => Assert.Equal(skill, journal.Calls(teamSpace!)[^1].Call.Skill);

    [Then(@"aucune question n'est posée à l'IA")]
    public void NoQuestionIsAsked() => Assert.Empty(engine.Questions());

    [Then(@"les skills de l'espace ne sont pas lus")]
    public void TheSkillsAreNotRead() => Assert.Equal(0, skillFiles.Readings());

    private AskedSkill Asked(string name) =>
        LastQuestion().Skills.FirstOrDefault(skill => skill.Name == name)
        ?? throw new Xunit.Sdk.XunitException("skill non reçu : " + name + " dans " + LastQuestion());

    private AiQuestion LastQuestion()
    {
        var questions = engine.Questions();
        Assert.True(questions.Count > 0, "aucune question posée à l'IA");
        return questions[^1];
    }

    private ValueProvenance Value(string field)
    {
        var path = "request.body." + field;
        return review!.Items.Where(item => item.Key.Operation == OrderContracts.CreateContract).SelectMany(item => item.Values).FirstOrDefault(traced => traced.Path == path)
            ?? throw new Xunit.Sdk.XunitException("aucune valeur en " + path + " : " + review.Items);
    }

    private sealed class EmptyWriter : IApiExamplesWriterGateway
    {
        public string Write(ApiIdentity api, ExampleSet examples) => "";
    }
}
