// Bindings of microcks-contracts.feature, from scripts/migration/steps2reqnroll.py on MicrocksContractsSteps.java: Microcks is
// an in-memory gateway holding the APIs a scenario imported; the scenarios enter through the use cases of Test design
// (ListImportedApisUseCase, RetrieveImportedContractUseCase, InspectContractUseCase) and GenerateExamplesUseCase. Scenario
// names start with their number (S1_, S2_).
using Foundry.Application.Design;
using Foundry.Application.ImportedApis;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.MicrocksContracts;

[Binding]
public sealed class MicrocksContractsSteps
{
    private const string Proposal = "proposal-microcks";

    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");

    private static readonly OperationKey[] OrderOperations =
    [
        new("POST /orders"), new("GET /orders"), new("GET /orders/{id}"), new("PUT /orders/{id}"),
        new("DELETE /orders/{id}"), new("POST /orders/{id}/cancel"),
    ];

    private static readonly ContractDocument OrderContractInMicrocks = new("Order API-1.3.yaml", "contrat Order API 1.3 importé dans Microcks");
    private static readonly ContractDocument OrderContractFile = new("order-api-1.3.yaml", "contrat Order API 1.3 chargé depuis un fichier");
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");

    private readonly InMemoryMicrocks microcks = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly ListImportedApisUseCase listImportedApis;
    private readonly RetrieveImportedContractUseCase retrieveImportedContract;
    private readonly InspectContractUseCase inspectContract;
    private readonly GenerateExamplesUseCase generateExamples;

    private ContractOverviewViewModel? overview;
    private ContractDocument? chosen;
    private Exception? listingRefusal;

    /// <summary>Karim's team space has its seed, so that a generation can run; the seed decides no outcome of these scenarios.</summary>
    public MicrocksContractsSteps()
    {
        listImportedApis = new ListImportedApisUseCase(new ApiOwnership(microcks, new IdentifyRepositoryOwnerUseCase(new NoBindings())));
        retrieveImportedContract = new RetrieveImportedContractUseCase(microcks);
        inspectContract = new InspectContractUseCase(contractReader);
        generateExamples = new GenerateExamplesUseCase(
            new RetrieveGenerationSettingsUseCase(teamFolder),
            contractReader,
            new NameWriter(),
            new SubmitProposalUseCase(proposals),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource());
        teamFolder.Configure(PaymentsTeam, "4211");
    }

    // S1_Karim choisit Order API 1.3 importée dans Microcks et Foundry affiche ses 6 opérations
    [Given(@"Order API 1.3 importée dans Microcks avec 6 opérations")]
    public void OrderApiImportedInMicrocks()
    {
        microcks.ImportApi(OrderApi, OrderContractInMicrocks);
        contractReader.Prepare(OrderContractInMicrocks.Name, ContractMother.RestContract(OrderApi.DisplayName(), OrderOperations));
    }

    [When(@"^Karim choisit « ([^»]+) » parmi les API de Microcks comme contrat d'entrée$")]
    public void KarimChoosesAnImportedApi(string api)
    {
        var listed = listImportedApis.List().Apis.Select(owned => owned.Api).FirstOrDefault(candidate => candidate.DisplayName() == api)
            ?? throw new Xunit.Sdk.XunitException(api + " est proposée parmi les API de Microcks");
        chosen = retrieveImportedContract.Retrieve(listed);
        overview = inspectContract.Inspect(new InspectContractQuery(chosen));
    }

    [Then(@"^Foundry affiche les (\d+) opérations d'Order API 1.3$")]
    public void FoundryShowsTheOperations(int count)
    {
        Assert.NotNull(overview);
        Assert.Equal("Order API", overview.ApiName);
        Assert.Equal("1.3", overview.ApiVersion);
        Assert.Equal(count, overview.Operations.Count);
        Assert.Equal(OrderOperations, overview.Operations);
    }

    [Then(@"la génération part du contrat d'Order API 1.3")]
    public void TheGenerationStartsFromTheChosenContract()
    {
        generateExamples.Generate(new GenerateExamplesCommand(Proposal, PaymentsTeam, chosen!));
        var review = new RetrieveProposalUseCase(proposals).Handle(new RetrieveProposalQuery(new ProposalId(Proposal), PaymentsTeam));
        Assert.Equal(OrderApi, review.Subject.Api);
        Assert.Equal(OrderOperations, review.Items.Select(item => item.Key.Operation).Distinct());
    }

    // S2_Karim apprend que Microcks est indisponible et garde ses autres contrats
    [Given(@"Microcks arrêté")]
    public void MicrocksStopped()
    {
        microcks.ImportApi(OrderApi, OrderContractInMicrocks);
        microcks.Stop();
        contractReader.Prepare(OrderContractFile.Name, ContractMother.RestContract(OrderApi.DisplayName(), OrderOperations));
    }

    [When(@"Karim liste les contrats")]
    public void KarimListsTheContracts()
    {
        try
        {
            listImportedApis.List();
        }
        catch (MicrocksUnavailableException refusal)
        {
            listingRefusal = refusal;
        }
    }

    [Then(@"Foundry signale Microcks indisponible")]
    public void FoundryReportsMicrocksUnavailable() =>
        Assert.IsType<MicrocksUnavailableException>(listingRefusal);

    [Then(@"le contrat d'Order API 1.3 chargé depuis un fichier reste utilisable")]
    public void TheUploadedContractStaysUsable()
    {
        var uploaded = inspectContract.Inspect(new InspectContractQuery(OrderContractFile));
        Assert.Equal(OrderOperations, uploaded.Operations);
    }

    /// <summary>The Java scenario gave the bindings as a lambda (<c>RepositoryOwners::none</c>): no repository is bound to a team space.</summary>
    private sealed class NoBindings : IInstanceBindings
    {
        public RepositoryOwners Owners() => RepositoryOwners.None();
    }

    /// <summary>The Java scenario gave the writer as a lambda returning the API's display name.</summary>
    private sealed class NameWriter : IApiExamplesWriterGateway
    {
        public string Write(ApiIdentity api, ExampleSet examples) => api.DisplayName();
    }
}
