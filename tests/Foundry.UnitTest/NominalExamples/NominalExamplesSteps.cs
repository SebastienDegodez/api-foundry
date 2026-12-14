// Bindings of nominal-examples-zip.feature: every scenario enters through the use cases of Test design and Proposal and
// decision, with in-memory doubles of their gateways. Scenario names start with their number (S1_…S4_).
using Foundry.Application.TeamSpace;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using Foundry.Infrastructure.Design;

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
    private readonly AcceptItemUseCase acceptItem;
    private readonly ApproveProposalUseCase approveProposal;
    private readonly RetrieveProposalUseCase retrieveProposal;
    private readonly DownloadExamplesArchiveUseCase downloadArchive;

    private ContractDocument? contract;
    private List<OperationKey> contractOperations = [];
    private ProposalReviewViewModel? reviewBeforeApproval;
    private Exception? downloadBeforeApproval;
    private ExamplesArchiveViewModel? archive;
    private ApprovalRefusedException? approvalRefusal;
    private ContractOverviewViewModel? overview;
    private ContractNotSupportedException? loadingRefusal;

    public NominalExamplesSteps()
    {
        generateExamples = new GenerateExamplesUseCase(
            new TeamGenerationSettings(new TeamSpaceSettings(SeededTeamFolder(), new NoTeamAiChoices())),
            contractReader,
            new FixedApiExamplesWriter(),
            new ProposalSubmissions(new SubmitProposalUseCase(proposals)),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource());
        inspectContract = new InspectContractUseCase(contractReader);
        acceptItem = new AcceptItemUseCase(proposals, proposals, new InMemoryDecisionJournal(), new FixedDecisionClock());
        approveProposal = new ApproveProposalUseCase(proposals, proposals, DeliveryGates.Gate(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()), DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()));
        retrieveProposal = new RetrieveProposalUseCase(proposals);
        downloadArchive = new DownloadExamplesArchiveUseCase(proposals, new FixedArchiveWriter());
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

    // S2_Karim télécharge l'archive des exemples une fois la proposition approuvée
    // S3_Karim est refusé quand il approuve alors qu'un exemple attend une décision
    [Given(@"^une proposition d'exemples du contrat « ([^»]+) » où :$")]
    public void AProposalWithDecisions(string contractName, DataTable decisions)
    {
        var rows = decisions.Rows.ToList();
        PrepareContract(contractName, [.. rows.Select(row => row["opération"])]);
        generateExamples.Generate(new GenerateExamplesCommand(ProposalName, TeamSpace, contract!));
        foreach (var operation in rows.Where(row => row["décision"] == "acceptée").Select(row => ContractMother.Operation(row["opération"])))
        {
            acceptItem.Handle(new AcceptItemCommand(ProposalId(), TeamSpace, new ReviewItemKey(operation, new ItemName(NominalItem)), new Reviewer("Claire")));
        }
    }

    [When("Karim approuve puis télécharge les exemples")]
    public void KarimApprovesThenDownloads()
    {
        reviewBeforeApproval = CurrentReview();
        try
        {
            downloadArchive.Handle(new DownloadExamplesArchiveQuery(ProposalId(), TeamSpace));
        }
        catch (ArchiveUnavailableException refusal)
        {
            downloadBeforeApproval = refusal;
        }

        approveProposal.Handle(new ApproveProposalCommand(ProposalId(), TeamSpace));
        archive = downloadArchive.Handle(new DownloadExamplesArchiveQuery(ProposalId(), TeamSpace));
    }

    [Then(@"^l'archive « ([^»]+) » contient un fichier APIExamples « ([^»]+) » valide contre le schéma v1alpha1$")]
    public void TheArchiveHoldsTheExamplesFile(string archiveName, string entry)
    {
        // The v1alpha1 validity of the written file needs the real writer: NominalExamplesApiIT proves it.
        Assert.NotNull(archive);
        Assert.Equal(new ArchiveName(archiveName), archive.ArchiveName);
        Assert.Equal([entry], archive.Entries);
    }

    [Then("avant l'approbation, aucun téléchargement n'est proposé")]
    public void NoDownloadBeforeApproval()
    {
        Assert.NotNull(reviewBeforeApproval);
        Assert.False(reviewBeforeApproval.Approved);
        Assert.IsType<ArchiveUnavailableException>(downloadBeforeApproval);
    }

    [When("Karim approuve la proposition")]
    public void KarimApproves()
    {
        try
        {
            approveProposal.Handle(new ApproveProposalCommand(ProposalId(), TeamSpace));
        }
        catch (ApprovalRefusedException refusal)
        {
            approvalRefusal = refusal;
        }
    }

    [Then(@"^l'approbation est refusée avec la raison « (\d+) exemples? en attente »$")]
    public void TheApprovalIsRefused(int pendingCount)
    {
        Assert.NotNull(approvalRefusal);
        Assert.Equal(pendingCount, approvalRefusal.PendingCount);
    }

    [Then("aucun ZIP n'est proposé")]
    public void NoArchiveIsOffered() =>
        Assert.Throws<ArchiveUnavailableException>(() => downloadArchive.Handle(new DownloadExamplesArchiveQuery(ProposalId(), TeamSpace)));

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

    private ProposalReviewViewModel CurrentReview() => retrieveProposal.Handle(new RetrieveProposalQuery(ProposalId(), TeamSpace));

    private static ProposalId ProposalId() => new(ProposalName);

    /// <summary>The team space of these scenarios has a seed: no outcome of story #23 depends on its value.</summary>
    private static InMemoryTeamFolder SeededTeamFolder()
    {
        InMemoryTeamFolder folder = new();
        folder.Configure(TeamSpace, "4211");
        return folder;
    }
}
