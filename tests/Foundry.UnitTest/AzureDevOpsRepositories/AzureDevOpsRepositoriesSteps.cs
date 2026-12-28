using Foundry.UnitTest.Authorization;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Proposals;
// Bindings of azure-devops-repositories.feature: the scenarios enter through the use cases of Test design
// (RetrieveRepositoryContract, InspectContract, GenerateExamples) and of Proposal and decision (OpenPullRequest), with an
// in-memory Azure DevOps repository, an in-memory delivery port and the scripted double of the gateway IDeliveryChecks.
// Scenario names start with their number (S1_…S5_).
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.AzureDevOpsRepositories;

[Binding]
public sealed class AzureDevOpsRepositoriesSteps
{
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");

    private static readonly OperationKey[] OrderOperations =
    [
        new("POST /orders"), new("GET /orders"), new("GET /orders/{id}"), new("PUT /orders/{id}"), new("DELETE /orders/{id}"),
        new("POST /orders/{id}/cancel"),
    ];

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Proposal = new("7f3a9c2e-41d0-4b8e-9c3a-0e5f1a2b3c4d");
    private const string ExamplesFile = "examples/order-api-1.3.examples.yaml";

    private static readonly SubmittedFile OrderContract = new("openapi.yaml",
        "openapi: 3.0.3\ninfo:\n  title: Order API\n  version: \"1.3\"\npaths: {}\n");

    private static readonly Dictionary<string, DeliveryCheck> Checks = new() { ["APIExamples valides"] = DeliveryCheck.ApiExamplesValid };
    private static readonly ReviewItemDraft Nominal = new(new OperationKey("GET /orders"), "nominal", "nominal");

    private static readonly Dictionary<TeamSpaceId, AllowedRepositories> Allowed = new()
    {
        [Payments] = new AllowedRepositories([new RepositoryName(Forge.AzureDevOps, "contoso/Payments/order-api")]),
    };

    private readonly InMemoryAzureDevOpsContracts repositories = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryAzureDevOpsForge forge = new();
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly SubmitProposalUseCase submitProposal;
    private readonly RetrieveRepositoryContractUseCase retrieveRepositoryContract;
    private readonly InspectContractUseCase inspectContract;
    private readonly ProposeContractExamplesUseCase generateExamples;
    private readonly AcceptItemUseCase acceptItem;
    private readonly EditPullRequestDescriptionUseCase editDescription;
    private readonly OpenPullRequestUseCase openPullRequest;
    private readonly RetrieveOpenedPullRequestUseCase retrieveOpened;
    private readonly InMemoryDecisionJournal journal = new();

    private ContractDocument? read;
    private ContractOverviewViewModel? overview;
    private OpenedPullRequest? opened;
    private Exception? refusal;

    /// <summary>
    /// Karim's team space has its seed, so that a generation can run; the seed decides no outcome of these scenarios.
    /// </summary>
    public AzureDevOpsRepositoriesSteps()
    {
        submitProposal = new SubmitProposalUseCase(proposals, Contributor.OfTheTeam);
        var gate = DeliveryGates.Sources(DeliveryGates.KeepFiles, checks);
        var access = AdminBindings.DeclaredAndBound(AdminBindings.Settings(teamSpace => Allowed.GetValueOrDefault(teamSpace, AllowedRepositories.None())));
        retrieveRepositoryContract = new RetrieveRepositoryContractUseCase(repositories, access, Contributor.OfTheTeam);
        inspectContract = new InspectContractUseCase(contractReader);
        generateExamples = ContractExampleProposals.Of(new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())), contractReader, new DisplayNameWriter(),
            AlgorithmCatalog.Of([]), new SeededDrawSource());
        acceptItem = new AcceptItemUseCase(proposals.ToChange(), proposals, journal, new FixedDecisionClock());
        editDescription = new EditPullRequestDescriptionUseCase(proposals.ToChange(), proposals);
        openPullRequest = TraceDoubles.OpenPullRequest(proposals, proposals, gate, forge, access, new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
            TraceDoubles.Journals(journal, new FixedDecisionClock()));
        retrieveOpened = TraceDoubles.RetrieveOpenedPullRequest(proposals, journal);
        teamFolder.Configure(Payments, "4211");
    }

    // S1_Karim déclare le contrat openapi.yaml du dépôt Azure DevOps order-api comme source et Foundry affiche ses opérations
    [Given(@"^le contrat OpenAPI « ([^»]+) » d'Order API 1.3 avec (\d+) opérations sur la branche « ([^»]+) » du dépôt Azure DevOps « ([^»]+) »$")]
    public void AContractOnABranch(string path, int count, string branch, string repository)
    {
        ContractDocument contract = new(path, "contrat Order API 1.3 de " + repository);
        repositories.Put(ContractLocation.Of(Forge.AzureDevOps, repository, branch, path), contract);
        contractReader.Prepare(path, ContractMother.RestContract(OrderApi.DisplayName(), OrderOperations));
        Assert.Equal(count, OrderOperations.Length);
    }

    [When("^Karim déclare comme source le fichier « ([^»]+) » de la branche « ([^»]+) » du dépôt Azure DevOps « ([^»]+) »$")]
    public async Task KarimDeclaresTheFile(string path, string branch, string repository)
    {
        read = await retrieveRepositoryContract.HandleAsync(new RetrieveRepositoryContractQuery(Payments, ContractLocation.Of(Forge.AzureDevOps, repository, branch, path)), TestContext.Current.CancellationToken);
        overview = await inspectContract.HandleAsync(new InspectContractQuery(read), TestContext.Current.CancellationToken);
    }

    [Then(@"^Foundry affiche les (\d+) opérations d'Order API 1.3 lues dans le dépôt Azure DevOps$")]
    public void FoundryShowsTheOperations(int count)
    {
        Assert.NotNull(overview);
        Assert.Equal("Order API", overview.ApiName);
        Assert.Equal("1.3", overview.ApiVersion);
        Assert.Equal(count, overview.Operations.Count);
        Assert.Equal(OrderOperations, overview.Operations);
    }

    [Then("la génération part du contrat lu dans le dépôt Azure DevOps")]
    public async Task TheGenerationStartsFromTheContractRead()
    {
        await generateExamples.HandleAsync(new GenerateExamplesQuery(Proposal.Value, Payments, read!), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        var review = await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new RetrieveProposalQuery(Proposal, Payments), TestContext.Current.CancellationToken);
        Assert.Equal(OrderApi, review.Subject.Api);
        Assert.Equal(OrderOperations, review.Items.Select(item => item.Key.Operation).Distinct());
    }

    // S2_Karim ouvre la PR Azure DevOps d'une proposition relue et une branche dédiée la porte avec le titre et la description relus
    [Given("^une proposition relue d'« Order API 1.3 » à livrer dans Azure DevOps, dont les contrôles sont au vert$")]
    public async Task AReviewedProposalWithGreenChecks() => await SubmitAndReview("apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n");

    [Given("^la description de PR relue pour Azure DevOps « ([^»]+) » avec le texte « ([^»]+) »$")]
    public async Task TheReviewedDescription(string title, string body) =>
        await editDescription.HandleAsync(new EditPullRequestDescriptionCommand(Proposal, Payments, title, body), TestContext.Current.CancellationToken);

    [When("^Karim (?:ouvre|tente d'ouvrir) la PR Azure DevOps sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")]
    public async Task KarimOpensThePullRequest(string @base, string repository)
    {
        try
        {
            await openPullRequest.HandleAsync(new OpenPullRequestCommand(Proposal, Payments, RepositoryBranch.Of(Forge.AzureDevOps, repository, @base),
                new Reviewer("Karim")), TestContext.Current.CancellationToken);
            opened = await retrieveOpened.HandleAsync(new RetrieveOpenedPullRequestQuery(Proposal, Payments), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is DeliveryBlockedException or ForgePermissionMissingException)
        {
            refusal = refused;
        }
    }

    [Then("^la branche « ([^»]+) », propre à la proposition, est poussée dans Azure DevOps depuis « ([^»]+) » avec le fichier « ([^»]+) »$")]
    public void TheBranchIsPushed(string branch, string @base, string file)
    {
        Assert.NotNull(opened);
        Assert.Equal(new BranchName(branch), opened.Branch);
        var delivery = OnlyDelivery();
        Assert.Equal(Forge.AzureDevOps, delivery.Base().Repository.Forge);
        Assert.Equal(new BranchName(branch), delivery.Branch());
        Assert.Equal(new BranchName(@base), delivery.Base().Branch);
        Assert.Equal([file], delivery.Files().Paths());
    }

    [Then("^la PR Azure DevOps « ([^»]+) » est ouverte avec la description « ([^»]+) »$")]
    public void ThePullRequestCarriesTheReviewedText(string title, string body)
    {
        var delivery = OnlyDelivery();
        Assert.Equal(title, delivery.Description().Title.Value);
        Assert.Equal(body, delivery.Description().Body.Value);
    }

    // S3_Karim ne peut pas ouvrir la PR Azure DevOps quand le fichier APIExamples est invalide
    [Given("^une proposition relue d'« Order API 1.3 » à livrer dans Azure DevOps, dont le fichier APIExamples « ([^»]+) » contient la propriété inconnue « ([^»]+) » à sa racine$")]
    public async Task AReviewedProposalWithAnUnknownProperty(string path, string property)
    {
        checks.Finds(DeliveryCheck.ApiExamplesValid, new CheckFinding(FindingReason.UnknownProperty, path, property));
        await SubmitAndReview(property + ": relu par Karim\nkind: APIExamples\n");
    }

    [Then("la PR Azure DevOps n'est pas ouverte")]
    public void ThePullRequestIsNotOpened()
    {
        Assert.Null(opened);
        Assert.Empty(forge.Pushed());
    }

    [Then("^Foundry nomme le contrôle en échec « ([^»]+) » et sa cause « ([^»]+) »$")]
    public void TheFailedCheckIsNamed(string check, string cause)
    {
        var blocked = Assert.IsType<DeliveryBlockedException>(refusal);
        Assert.Equal([Checks[check]], blocked.Failed().Select(result => result.Check));
        Assert.Equal([cause], blocked.Failed()[0].Findings.Select(finding => finding.Detail()));
    }

    // S4_Karim apprend que le jeton Azure DevOps n'a pas le droit d'écrire sur le code
    [Given("^un jeton Azure DevOps sans le droit « ([^»]+) » sur le dépôt « ([^»]+) »$")]
    public void ATokenWithoutTheRight(string right, string repository)
    {
        Assert.Equal("Code (Read & Write)", right);
        forge.WithoutCodeWrite();
    }

    [Then("^l'erreur nomme le droit Azure DevOps manquant « ([^»]+) »$")]
    public void TheErrorNamesTheMissingRight(string right) =>
        Assert.Equal(right, Assert.IsType<ForgePermissionMissingException>(refusal).Permission);

    [Then("aucune branche n'est poussée dans Azure DevOps")]
    public void NoBranchIsPushed()
    {
        Assert.Null(opened);
        Assert.Empty(forge.Pushed());
    }

    // S5_Claire, d'une autre équipe, ne lit pas le contrat du dépôt Azure DevOps de l'équipe de Karim
    [When("^Claire, de l'équipe « ([^»]+) », déclare comme source le fichier « ([^»]+) » de la branche « ([^»]+) » du dépôt Azure DevOps « ([^»]+) »$")]
    public async Task AnotherTeamDeclaresTheFile(string team, string path, string branch, string repository)
    {
        try
        {
            read = await retrieveRepositoryContract.HandleAsync(new RetrieveRepositoryContractQuery(new TeamSpaceId(team),
                ContractLocation.Of(Forge.AzureDevOps, repository, branch, path)), TestContext.Current.CancellationToken);
        }
        catch (RepositoryContractNotFoundException notFound)
        {
            refusal = notFound;
        }
    }

    [Then("^le contrat Azure DevOps n'est pas trouvé, comme un fichier absent$")]
    public void TheContractIsNotFound()
    {
        Assert.IsType<RepositoryContractNotFoundException>(refusal);
        Assert.Null(read);
    }

    [Then("^le dépôt Azure DevOps n'est pas lu$")]
    public void TheRepositoryIsNotRead() => Assert.Equal(0, repositories.Reads);

    private async Task SubmitAndReview(string examples)
    {
        await submitProposal.HandleAsync(new SubmitProposalCommand(Proposal, Payments, "Order API", "1.3", "order-api-1.3",
            [new SubmittedFile(ExamplesFile, examples)], [Nominal], [], [], [], OrderContract), TestContext.Current.CancellationToken);
        await acceptItem.HandleAsync(new AcceptItemCommand(Proposal, Payments, new ReviewItemKey(Nominal.Operation, new ItemName(Nominal.ItemName)),
            new Reviewer("Karim")), TestContext.Current.CancellationToken);
    }

    private Foundry.Domain.Proposal.PullRequestDelivery OnlyDelivery() => Assert.Single(forge.Pushed());

    /// <summary>The APIExamples writer of these scenarios: the API's display name.</summary>
    private sealed class DisplayNameWriter : IApiExamplesWriterGateway
    {

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(api.DisplayName());
    }

    /// <summary>No administrator's binding: every repository is common.</summary>
    private sealed class NoBindings : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }
}
