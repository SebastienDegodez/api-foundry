// Bindings of team-space.feature: two team spaces on one instance, each with its in-memory team folder, entering through
// the use cases of Team context and Test design. Scenario names start with their number (S1_…S3_).
using System.Globalization;
using System.Text;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.TeamSpace;

[Binding]
public sealed class TeamSpaceSteps
{
    private const string Pastry = "API Pastry 2.0";

    private static readonly string[] PastryOperations = ["lister les pâtisseries", "lire une pâtisserie", "modifier une pâtisserie"];

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly RetrieveGenerationSeedUseCase retrieveSeed;
    private readonly ListDictionariesUseCase listDictionaries;
    private readonly ProposeContractExamplesUseCase generateExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private ListDictionariesViewModel? listed;
    private TeamSpaceId? generatingSpace;
    private List<string> firstFiles = [];
    private List<string> secondFiles = [];
    private Exception? generationRefusal;

    public TeamSpaceSteps()
    {
        retrieveSeed = new RetrieveGenerationSeedUseCase(teamFolder);
        listDictionaries = new ListDictionariesUseCase(teamFolder);
        generateExamples = ContractExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            contractReader,
            new ExamplesEchoWriter(),
            new ProposalSubmissions(new SubmitProposalUseCase(proposals)),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource());
        retrieveProposal = new RetrieveProposalUseCase(proposals);
    }

    // S1_Un membre de claims-team ne voit pas le dictionnaire de payments-team
    [Given(@"^le dictionnaire « ([^»]+) » dans l'espace « ([^»]+) »$")]
    public void ADictionaryInTeamSpace(string dictionary, string teamSpace)
    {
        teamFolder.AddDictionary(new TeamSpaceId(teamSpace), new DictionaryName(dictionary));
    }

    [Given(@"^l'espace « ([^»]+) » sur la même instance$")]
    public void AnotherTeamSpaceOnTheSameInstance(string teamSpace)
    {
        teamFolder.OpenSpace(new TeamSpaceId(teamSpace));
    }

    [When(@"^un membre de « ([^»]+) » liste ses dictionnaires$")]
    public async Task AMemberListsTheirDictionaries(string teamSpace)
    {
        listed = await listDictionaries.ListAsync(new TeamSpaceId(teamSpace), TestContext.Current.CancellationToken);
    }

    [Then(@"^le dictionnaire « ([^»]+) » n'apparaît pas$")]
    public void TheDictionaryDoesNotAppear(string dictionary)
    {
        Assert.NotNull(listed);
        Assert.DoesNotContain(dictionary, listed.Names);
    }

    [Then(@"^un membre de « ([^»]+) » voit le dictionnaire « ([^»]+) »$")]
    public async Task AMemberSeesTheDictionary(string teamSpace, string dictionary)
    {
        var own = await listDictionaries.ListAsync(new TeamSpaceId(teamSpace), TestContext.Current.CancellationToken);
        Assert.Equal([dictionary], own.Names);
    }

    // S2_Karim obtient des fichiers identiques en générant deux fois avec la graine 4211
    [Given(@"^la graine (\d+) dans la configuration de « ([^»]+) »$")]
    public void TheSeedInTheConfiguration(string seed, string teamSpace) => teamFolder.Configure(new TeamSpaceId(teamSpace), seed);

    [When(@"^Karim génère deux fois les exemples d'API Pastry 2.0 dans « ([^»]+) »$")]
    public async Task KarimGeneratesTwice(string teamSpace)
    {
        generatingSpace = new TeamSpaceId(teamSpace);
        firstFiles = await GeneratedFiles("generation-1");
        secondFiles = await GeneratedFiles("generation-2");
    }

    [Then(@"les deux jeux de fichiers sont identiques octet pour octet")]
    public void BothFileSetsAreIdenticalByteForByte()
    {
        Assert.NotEmpty(firstFiles);
        Assert.Equal(firstFiles.Count, secondFiles.Count);
        for (var file = 0; file < firstFiles.Count; file++)
        {
            Assert.Equal(Encoding.UTF8.GetBytes(firstFiles[file]), Encoding.UTF8.GetBytes(secondFiles[file]));
        }
    }

    [Then(@"^la graine retenue pour la génération est (\d+)$")]
    public async Task TheSeedOfTheGenerationIs(string seed)
    {
        Assert.Equal(new Seed(seed), (await retrieveSeed.RetrieveAsync(generatingSpace!, TestContext.Current.CancellationToken)).Seed);
    }

    // S3_Karim est refusé quand il génère sans graine dans la configuration
    [Given(@"^une configuration de « ([^»]+) » sans graine$")]
    public void AConfigurationWithoutSeed(string teamSpace) => teamFolder.ConfigureWithoutSeed(new TeamSpaceId(teamSpace));

    [When(@"^Karim génère les exemples d'API Pastry 2.0 dans « ([^»]+) »$")]
    public async Task KarimGenerates(string teamSpace)
    {
        generatingSpace = new TeamSpaceId(teamSpace);
        try
        {
            await Generate("generation-refused");
        }
        catch (SeedMissingException refusal)
        {
            generationRefusal = refusal;
        }
    }

    [Then(@"la génération est refusée")]
    public async Task TheGenerationIsRefused()
    {
        Assert.IsType<SeedMissingException>(generationRefusal);
        await Assert.ThrowsAsync<ProposalNotFoundException>(() => retrieveProposal.HandleAsync(new RetrieveProposalQuery(new ProposalId("generation-refused"), generatingSpace!), TestContext.Current.CancellationToken));
    }

    [Then(@"^le refus nomme le fichier « ([^»]+) » et la clé manquante « ([^»]+) »$")]
    public void TheRefusalNamesTheFileAndKey(string file, string key)
    {
        var refusal = Assert.IsType<SeedMissingException>(generationRefusal);
        Assert.Equal(file, refusal.File);
        Assert.Equal(key, refusal.Key);
    }

    private async Task<List<string>> GeneratedFiles(string proposalId)
    {
        await Generate(proposalId);
        return [.. (await retrieveProposal.HandleAsync(new RetrieveProposalQuery(new ProposalId(proposalId), generatingSpace!), TestContext.Current.CancellationToken)).Files.Select(file => file.Path + "\n" + file.Content)];
    }

    private async Task Generate(string proposalId)
    {
        var contract = ContractMother.Document(Pastry);
        contractReader.Prepare(contract.Name, ContractMother.RestContract(Pastry, [.. PastryOperations.Select(ContractMother.Operation)]));
        await generateExamples.HandleAsync(new GenerateExamplesCommand(proposalId, generatingSpace!, contract), TestContext.Current.CancellationToken);
    }
}
