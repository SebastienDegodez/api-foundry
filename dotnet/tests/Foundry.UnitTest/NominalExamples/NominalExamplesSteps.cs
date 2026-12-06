// Bindings of nominal-examples-zip.feature, from scripts/migration/steps2reqnroll.py on NominalExamplesSteps.java: every
// scenario enters through the use cases of Test design and Proposal and decision, with in-memory doubles of their gateways.
// Scenario names start with their number (S1_…S4_). S1 and S4 run; S2 and S3 accept, approve and download through
// AcceptItem and ApproveProposal (EP-011-S11 proposal half, M4): they wait in PendingScenarios, and their steps are bound by
// that half with the use cases they enter through (DownloadExamplesArchiveUseCase and its double are ported here).
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.NominalExamples;

[Binding]
public sealed class NominalExamplesSteps
{
    private static readonly TeamSpaceId TeamSpace = new("default");
    private const string ProposalName = "proposal-1";
    private const string NominalItem = "nominal";

    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly GenerateExamplesUseCase generateExamples;
    private readonly InspectContractUseCase inspectContract;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private ContractDocument? contract;
    private List<OperationKey> contractOperations = [];
    private ContractOverviewViewModel? overview;
    private ContractNotSupportedException? loadingRefusal;

    public NominalExamplesSteps()
    {
        generateExamples = new GenerateExamplesUseCase(
            new RetrieveGenerationSettingsUseCase(SeededTeamFolder()),
            contractReader,
            new FixedApiExamplesWriter(),
            new SubmitProposalUseCase(proposals),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource());
        inspectContract = new InspectContractUseCase(contractReader);
        retrieveProposal = new RetrieveProposalUseCase(proposals);
    }

    // S1_Karim obtient un exemple nominal pour chaque opération du contrat
    [Given(@"^le contrat « ([^»]+) » de (\d+) opérations :$")]
    public void ARestContract(string contractName, int operationCount, DataTable operations)
    {
        PrepareContract(contractName, [.. operations.Rows.Select(row => row["opération"])]);
        Assert.Equal(operationCount, contractOperations.Count);
    }

    [When("Karim génère les exemples")]
    public void KarimGeneratesTheExamples() => generateExamples.Generate(new GenerateExamplesCommand(ProposalName, TeamSpace, contract!));

    [Then("chaque opération reçoit un exemple nominal conforme à son schéma de réponse")]
    public void EachOperationReceivesOneNominalExample()
    {
        // The conformance of each example to its response schema needs the real contract reader and writer: the entry
        // point's NominalExamplesApiIT proves it on the API Pastry 2.0 reference contract.
        var review = CurrentReview();
        var expected = contractOperations.Select(operation => new ReviewItemKey(operation, new ItemName(NominalItem))).ToList();
        Assert.Equal(expected, review.Items.Select(item => item.Key));
    }

    [Then(@"^chaque exemple porte la technique « ([^»]+) »$")]
    public void EachExampleCarriesTheTechnique(string technique)
    {
        var review = CurrentReview();
        Assert.NotEmpty(review.Items);
        Assert.All(review.Items, item => Assert.Equal(technique, item.Technique));
    }

    // S4_Karim est refusé quand il charge un contrat qui n'est pas REST
    [Given(@"^le contrat ([^«]+) « ([^»]+) »$")]
    public void ANonRestContract(string contractKind, string documentName)
    {
        contract = new ContractDocument(documentName, contractKind);
        contractReader.DeclareNonRest(documentName);
    }

    [When("Karim le charge")]
    public void KarimLoadsIt()
    {
        try
        {
            overview = inspectContract.Inspect(new InspectContractQuery(contract!));
        }
        catch (ContractNotSupportedException refusal)
        {
            loadingRefusal = refusal;
        }
    }

    [Then("le chargement est refusé avec un message qui cite les contrats REST pris en charge")]
    public void TheLoadingIsRefused()
    {
        // The message text lives in the message files of the entry point: NominalExamplesApiIT asserts it.
        Assert.NotNull(loadingRefusal);
        Assert.Equal(contract!.Name, loadingRefusal.DocumentName);
        Assert.Null(overview);
    }

    private void PrepareContract(string contractName, IReadOnlyList<string> operationNames)
    {
        contractOperations = [.. operationNames.Select(ContractMother.Operation)];
        contract = ContractMother.Document(contractName);
        contractReader.Prepare(contract.Name, ContractMother.RestContract(contractName, contractOperations));
    }

    private ProposalReviewViewModel CurrentReview() => retrieveProposal.Handle(new RetrieveProposalQuery(new ProposalId(ProposalName), TeamSpace));

    /// <summary>The team space of these scenarios has a seed: no outcome of story #23 depends on its value.</summary>
    private static InMemoryTeamFolder SeededTeamFolder()
    {
        InMemoryTeamFolder folder = new();
        folder.Configure(TeamSpace, "4211");
        return folder;
    }
}
