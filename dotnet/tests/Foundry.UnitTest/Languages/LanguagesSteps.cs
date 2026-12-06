// Bindings of languages.feature, from scripts/migration/steps2reqnroll.py on LanguagesSteps.java: every scenario enters
// through the use cases of Test design and Proposal and decision, with in-memory doubles of their gateways. The text a person
// reads lives in the message files of the entry point. S3 runs (generation and the proposal review); S1 prepares the pull
// request description (PreparePullRequestDescription) and S2 accepts and approves (AcceptItem, ApproveProposal): they wait in
// PendingScenarios for the proposal half (EP-011-S11, M4), which binds the two When steps and their use cases (acceptItem,
// approveProposal, preparePullRequestDescription, the decision journal and clock). The other steps are bound here.
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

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
    private readonly GenerateExamplesUseCase generateExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private TeamSpaceId teamSpace = new("default");
    private ContractDocument? contract;
    private Language? karim;
    private Language? claire;
    private ProposalReviewViewModel? generatedInEnglish;
    private ProposalReviewViewModel? generatedInFrench;

    public LanguagesSteps()
    {
        generateExamples = new GenerateExamplesUseCase(
            new RetrieveGenerationSettingsUseCase(teamFolder),
            contractReader,
            new FixedApiExamplesWriter(),
            new SubmitProposalUseCase(proposals),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource());
        retrieveProposal = new RetrieveProposalUseCase(proposals);
    }

    // S1_Karim prépare une description de PR dans la langue de son équipe
    [Given(@"^l'espace « ([^»]+) » réglé en (français|anglais)$")]
    public void ATeamSpaceSetTo(string teamSpaceName, string language)
    {
        teamSpace = new TeamSpaceId(teamSpaceName);
        pullRequestLanguages.Set(teamSpace, Chosen(language));
    }

    [Given(@"^une proposition d'exemples du contrat « ([^»]+) » dans l'espace « ([^»]+) »$")]
    public void AProposalOf(string contractName, string teamSpaceName)
    {
        PrepareContract(contractName);
        Generate("proposal-1", new TeamSpaceId(teamSpaceName));
    }

    [Given(@"^Karim a choisi l'(anglais|français)$")]
    public void KarimChose(string language) => karim = Chosen(language);

    [Then(@"^la description est en (français|anglais) quelle que soit la langue de Karim$")]
    public void TheDescriptionIsIn(string language)
    {
        Assert.NotNull(Description);
        Assert.Equal(Languages[language], Description.Language);
        Assert.Equal(Language.English, karim);
    }

    [Then(@"^elle cite le fichier « ([^»]+) » sans le traduire$")]
    public void ItCitesTheFile(string path)
    {
        Assert.NotNull(Description);
        Assert.Equal([path], Description.FilePaths);
    }

    // S2_Claire et Karim lisent le même message chacun dans sa langue
    [Given(@"^Claire a choisi le (français|anglais) et Karim l'(anglais|français)$")]
    public void ClaireAndKarimChose(string claireLanguage, string karimLanguage)
    {
        claire = Chosen(claireLanguage);
        karim = Chosen(karimLanguage);
    }

    [Then(@"^Claire le lit en (français|anglais)$")]
    public void ClaireReadsItIn(string language)
    {
        // The core gives one reason and its parameters to everyone; the entry point writes it in each person's language
        // (LanguagesApiIT asserts both texts).
        Assert.NotNull(Refusal);
        Assert.Equal(ShownPendingCount, Refusal.PendingCount);
        Assert.Equal(Languages[language], claire);
    }

    [Then(@"^Karim le lit en (français|anglais)$")]
    public void KarimReadsItIn(string language)
    {
        Assert.NotNull(Refusal);
        Assert.Equal(Languages[language], karim);
    }

    // S3_Les artefacts générés en anglais puis en français sont identiques
    [Given(@"^le contrat « ([^»]+) »$")]
    public void TheContract(string contractName) => PrepareContract(contractName);

    [When("Claire génère les exemples en anglais puis en français")]
    public void ClaireGeneratesInEnglishThenFrench()
    {
        // Generation takes no language: Claire's choice changes nothing it reads. LanguagesApiIT compares the files written
        // by the real writer.
        claire = Chosen("anglais");
        generatedInEnglish = Generate("proposal-en");
        claire = Chosen("français");
        generatedInFrench = Generate("proposal-fr");
    }

    [Then("les fichiers APIExamples sont identiques")]
    public void TheApiExamplesFilesAreIdentical()
    {
        Assert.NotNull(generatedInEnglish);
        Assert.NotNull(generatedInFrench);
        Assert.NotNull(claire);
        Assert.Equal(generatedInEnglish.Files, generatedInFrench.Files);
    }

    private ProposalReviewViewModel Generate(string proposalId)
    {
        Generate(proposalId, teamSpace);
        return retrieveProposal.Handle(new RetrieveProposalQuery(new ProposalId(proposalId), teamSpace));
    }

    private void PrepareContract(string contractName)
    {
        contract = ContractMother.Document(contractName);
        contractReader.Prepare(contract.Name, ContractMother.RestContract(contractName, [.. PastryOperations.Select(ContractMother.Operation)]));
    }

    private static Language Chosen(string language) => Language.PreferredAmong([LanguageTags[language]]);

    /// <summary>Generation needs the team's seed (story #32): every team space here has one.</summary>
    private void Generate(string proposalId, TeamSpaceId teamSpaceId)
    {
        teamFolder.Configure(teamSpaceId, "4211");
        generateExamples.Generate(new GenerateExamplesCommand(proposalId, teamSpaceId, contract!));
    }

    // Set by the When steps of the proposal half.
    private PullRequestDescription? Description { get; set; }

    private ApprovalRefusedException? Refusal { get; set; }

    private int ShownPendingCount { get; set; }
}
