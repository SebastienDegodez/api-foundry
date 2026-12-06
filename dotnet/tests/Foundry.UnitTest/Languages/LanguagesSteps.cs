// Bindings of languages.feature, from scripts/migration/steps2reqnroll.py on LanguagesSteps.java: every scenario enters
// through the use cases of Test design and Proposal and decision, with in-memory doubles of their gateways. The text a person
// reads lives in the message files of the entry point. S3 runs (generation and the proposal review); S1 prepares the pull
// request description (PreparePullRequestDescription) and S2 accepts and approves (AcceptItem, ApproveProposal): they wait in
// PendingScenarios for the proposal half (EP-011-S11, M4), which binds their steps.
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

    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly GenerateExamplesUseCase generateExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private readonly TeamSpaceId teamSpace = new("default");
    private ContractDocument? contract;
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
}
