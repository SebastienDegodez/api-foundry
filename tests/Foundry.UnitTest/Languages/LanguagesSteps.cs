using Foundry.UnitTest.Authorization;
// Bindings of languages.feature: every scenario enters through the use cases of Test design and Proposal and decision, with
// in-memory doubles of their gateways. The text a person reads lives in the message files of the entry point: LanguagesApiIT and
// LanguagesJourneyIT assert it in French and in English.
using Foundry.Application.TeamSpace;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.Languages;

[Binding]
public sealed class LanguagesSteps
{
    private static readonly string[] PastryOperations = ["lister les pâtisseries", "lire une pâtisserie", "modifier une pâtisserie"];
    private static readonly Dictionary<string, string> LanguageTags = new() { ["français"] = "fr", ["anglais"] = "en" };
    private static readonly Dictionary<string, Language> Languages = new() { ["français"] = Language.French, ["anglais"] = Language.English };

    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryPullRequestLanguages pullRequestLanguages = new();
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly ProposeContractExamplesUseCase generateExamples;
    private readonly AcceptItemUseCase acceptItem;
    private readonly ApproveProposalUseCase approveProposal;
    private readonly RetrieveProposalUseCase retrieveProposal;
    private readonly PreparePullRequestDescriptionUseCase preparePullRequestDescription;

    private TeamSpaceId teamSpace = new("default");
    private ContractDocument? contract;
    private Language? karim;
    private Language? claire;
    private PullRequestDescription? description;
    private ApprovalRefusedException? refusal;
    private int shownPendingCount;
    private ProposalReviewViewModel? generatedInEnglish;
    private ProposalReviewViewModel? generatedInFrench;

    public LanguagesSteps()
    {
        generateExamples = ContractExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            contractReader,
            new FixedApiExamplesWriter(),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource());
        acceptItem = new AcceptItemUseCase(proposals.ToChange(), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock());
        approveProposal = new ApproveProposalUseCase(proposals.ToChange(), proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()));
        retrieveProposal = new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam);
        preparePullRequestDescription = new PreparePullRequestDescriptionUseCase(proposals, DeliveryGates.Sources(pullRequestLanguages), Contributor.OfTheTeam);
    }

    // S1_Karim prépare une description de PR dans la langue de son équipe
    [Given(@"^l'espace « ([^»]+) » réglé en (français|anglais)$")]
    public void ATeamSpaceSetTo(string teamSpaceName, string language)
    {
        teamSpace = new TeamSpaceId(teamSpaceName);
        pullRequestLanguages.Set(teamSpace, Chosen(language));
    }

    [Given(@"^une proposition d'exemples du contrat « ([^»]+) » dans l'espace « ([^»]+) »$")]
    public async Task AProposalOf(string contractName, string teamSpaceName)
    {
        PrepareContract(contractName);
        await Generate("proposal-1", new TeamSpaceId(teamSpaceName));
    }

    [Given(@"^Karim a choisi l'(anglais|français)$")]
    public void KarimChose(string language) => karim = Chosen(language);

    [When("Karim prépare une description de PR")]
    public async Task KarimPreparesAPullRequestDescription() =>
        // Karim's language is no input of the query: the team space's is.
        description = await preparePullRequestDescription.HandleAsync(new PreparePullRequestDescriptionQuery(new ProposalId("proposal-1"), teamSpace), TestContext.Current.CancellationToken);

    [Then(@"^la description est en (français|anglais) quelle que soit la langue de Karim$")]
    public void TheDescriptionIsIn(string language)
    {
        Assert.NotNull(description);
        Assert.Equal(Languages[language], description.Language);
        Assert.Equal(Language.English, karim);
    }

    [Then(@"^elle cite le fichier « ([^»]+) » sans le traduire$")]
    public void ItCitesTheFile(string path)
    {
        Assert.NotNull(description);
        Assert.Equal([path], description.FilePaths);
    }

    // S2_Claire et Karim lisent le même message chacun dans sa langue
    [Given(@"^Claire a choisi le (français|anglais) et Karim l'(anglais|français)$")]
    public void ClaireAndKarimChose(string claireLanguage, string karimLanguage)
    {
        claire = Chosen(claireLanguage);
        karim = Chosen(karimLanguage);
    }

    [When(@"^le même message, « (\d+) exemples? en attente » à l'approbation, est affiché à chacun$")]
    public async Task TheSameMessageIsShownToEach(int pendingCount)
    {
        shownPendingCount = pendingCount;
        PrepareContract("API Pastry 2.0");
        await Generate("proposal-2", teamSpace);
        var operations = PastryOperations.Select(ContractMother.Operation).ToList();
        foreach (var operation in operations.Take(operations.Count - pendingCount))
        {
            await acceptItem.HandleAsync(new AcceptItemCommand(new ProposalId("proposal-2"), teamSpace, new ReviewItemKey(operation, new ItemName("nominal")), new Reviewer("Claire")), TestContext.Current.CancellationToken);
        }

        try
        {
            await approveProposal.HandleAsync(new ApproveProposalCommand(new ProposalId("proposal-2"), teamSpace), TestContext.Current.CancellationToken);
        }
        catch (ApprovalRefusedException refused)
        {
            refusal = refused;
        }
    }

    [Then(@"^Claire le lit en (français|anglais)$")]
    public void ClaireReadsItIn(string language)
    {
        // The core gives one reason and its parameters to everyone; the entry point writes it in each person's language
        // (LanguagesApiIT asserts both texts).
        Assert.NotNull(refusal);
        Assert.Equal(shownPendingCount, refusal.PendingCount);
        Assert.Equal(Languages[language], claire);
    }

    [Then(@"^Karim le lit en (français|anglais)$")]
    public void KarimReadsItIn(string language)
    {
        Assert.NotNull(refusal);
        Assert.Equal(Languages[language], karim);
    }

    // S3_Les artefacts générés en anglais puis en français sont identiques
    [Given(@"^le contrat « ([^»]+) »$")]
    public void TheContract(string contractName) => PrepareContract(contractName);

    [When("Claire génère les exemples en anglais puis en français")]
    public async Task ClaireGeneratesInEnglishThenFrench()
    {
        // Generation takes no language: Claire's choice changes nothing it reads. LanguagesApiIT compares the files written
        // by the real writer.
        claire = Chosen("anglais");
        generatedInEnglish = await Generate("proposal-en");
        claire = Chosen("français");
        generatedInFrench = await Generate("proposal-fr");
    }

    [Then("les fichiers APIExamples sont identiques")]
    public void TheApiExamplesFilesAreIdentical()
    {
        Assert.NotNull(generatedInEnglish);
        Assert.NotNull(generatedInFrench);
        Assert.NotNull(claire);
        Assert.Equal(generatedInEnglish.Files, generatedInFrench.Files);
    }

    private async Task<ProposalReviewViewModel> Generate(string proposalId)
    {
        await Generate(proposalId, teamSpace);
        return await retrieveProposal.HandleAsync(new RetrieveProposalQuery(new ProposalId(proposalId), teamSpace), TestContext.Current.CancellationToken);
    }

    private void PrepareContract(string contractName)
    {
        contract = ContractMother.Document(contractName);
        contractReader.Prepare(contract.Name, ContractMother.RestContract(contractName, [.. PastryOperations.Select(ContractMother.Operation)]));
    }

    private static Language Chosen(string language) => Language.PreferredAmong([LanguageTags[language]]);

    /// <summary>Generation needs the team's seed (story #32): every team space here has one.</summary>
    private async Task Generate(string proposalId, TeamSpaceId teamSpaceId)
    {
        teamFolder.Configure(teamSpaceId, "4211");
        await generateExamples.HandleAsync(new GenerateExamplesQuery(proposalId, teamSpaceId, contract!), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
    }
}
