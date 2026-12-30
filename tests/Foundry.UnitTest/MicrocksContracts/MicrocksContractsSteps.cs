using Foundry.Infrastructure.ImportedApis;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Design;
// Bindings of microcks-contracts.feature: Microcks is an in-memory gateway holding the APIs a scenario imported; the scenarios
// enter through the use cases of Test design (ListImportedApisUseCase, RetrieveImportedContractUseCase,
// InspectContractUseCase) and ProposeContractExamplesUseCase. Scenario names start with their number (S1_, S2_).
using Foundry.Application.Design;
using Foundry.Application.ImportedApis;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.Authorization;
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
    private readonly ProposeContractExamplesUseCase generateExamples;

    private ContractOverviewViewModel? overview;
    private ContractDocument? chosen;
    private Exception? listingRefusal;

    /// <summary>Karim's team space has its seed, so that a generation can run; the seed decides no outcome of these scenarios.</summary>
    public MicrocksContractsSteps()
    {
        listImportedApis = new ListImportedApisUseCase(new DesignImportedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(microcks, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())), new InMemoryContractReader()))), new NoHiddenApis(), Contributor.OfTheTeam);
        retrieveImportedContract = new RetrieveImportedContractUseCase(microcks);
        inspectContract = new InspectContractUseCase(contractReader);
        generateExamples = ContractExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            contractReader,
            new DisplayNameApiExamplesWriter(),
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
    public async Task KarimChoosesAnImportedApi(string api)
    {
        var listed = (await listImportedApis.ListAsync(ImportedApiKinds.Rest, TestContext.Current.CancellationToken)).Apis.Select(owned => owned.Api).FirstOrDefault(candidate => candidate.DisplayName() == api)
            ?? throw new Xunit.Sdk.XunitException(api + " est proposée parmi les API de Microcks");
        chosen = await retrieveImportedContract.RetrieveAsync(listed, TestContext.Current.CancellationToken);
        overview = await inspectContract.HandleAsync(new InspectContractQuery(chosen), TestContext.Current.CancellationToken);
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
    public async Task TheGenerationStartsFromTheChosenContract()
    {
        await generateExamples.HandleAsync(new GenerateExamplesQuery(Proposal, PaymentsTeam, chosen!), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        var review = await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new RetrieveProposalQuery(new ProposalId(Proposal), PaymentsTeam), TestContext.Current.CancellationToken);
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
    public async Task KarimListsTheContracts()
    {
        try
        {
            await listImportedApis.ListAsync(ImportedApiKinds.Rest, TestContext.Current.CancellationToken);
        }
        catch (ImportedApisUnavailableException refusal)
        {
            listingRefusal = refusal;
        }
    }

    [Then(@"Foundry signale Microcks indisponible")]
    public void FoundryReportsMicrocksUnavailable() =>
        Assert.IsType<ImportedApisUnavailableException>(listingRefusal);

    [Then(@"le contrat d'Order API 1.3 chargé depuis un fichier reste utilisable")]
    public async Task TheUploadedContractStaysUsable()
    {
        var uploaded = await inspectContract.HandleAsync(new InspectContractQuery(OrderContractFile), TestContext.Current.CancellationToken);
        Assert.Equal(OrderOperations, uploaded.Operations);
    }

    /// <summary>No repository is bound to a team space.</summary>
    private sealed class NoBindings : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }
}
