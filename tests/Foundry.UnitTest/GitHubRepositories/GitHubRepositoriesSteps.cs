using Foundry.UnitTest.Authorization;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Design;
// Bindings of github-repositories.feature: the scenarios enter through the use cases of Test design
// (RetrieveRepositoryContract, InspectContract, GenerateExamples, ProposeRepositoryContractExamples) and of Proposal and
// decision (OpenPullRequest), with an in-memory repository, an in-memory delivery port and the scripted double of the gateway
// IDeliveryChecks. Scenario names start with their number (S1_…S11_).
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

namespace Foundry.UnitTest.GitHubRepositories;

[Binding]
public sealed class GitHubRepositoriesSteps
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

    private static readonly Dictionary<string, DeliveryCheck> Checks = new() { ["APIExamples valides contre v1alpha1"] = DeliveryCheck.ApiExamplesValid };
    private static readonly ReviewItemDraft Nominal = new(new OperationKey("GET /orders"), "nominal", "nominal");

    private readonly InMemoryRepositoryContracts repositories = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly ServedImports microcks = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryPullRequestForge forge = new();
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly SubmitProposalUseCase submitProposal;
    private readonly RetrieveRepositoryContractUseCase retrieveRepositoryContract;
    private readonly InspectContractUseCase inspectContract;
    private readonly ProposeContractExamplesUseCase generateExamples;
    private readonly AcceptItemUseCase acceptItem;
    private readonly EditPullRequestDescriptionUseCase editDescription;
    private readonly List<TeamBinding> bindings = [];
    private readonly OpenPullRequestUseCase openPullRequest;
    private readonly RetrieveOpenedPullRequestUseCase retrieveOpened;
    private readonly InMemoryDecisionJournal journal = new();
    private readonly ProposeRepositoryContractExamplesUseCase proposeRepositoryExamples;

    private readonly Dictionary<TeamSpaceId, AllowedRepositories> allowed = new()
    {
        [Payments] = new AllowedRepositories([new RepositoryName(Forge.GitHub, "payments/order-api")]),
    };

    private ContractDocument? read;
    private ContractOverviewViewModel? overview;
    private OpenedPullRequest? opened;
    private Exception? refusal;

    /// <summary>
    /// Karim's team space has its seed, so that a generation can run; the seed decides no outcome of these scenarios.
    /// </summary>
    public GitHubRepositoriesSteps()
    {
        submitProposal = new SubmitProposalUseCase(proposals, Contributor.OfTheTeam);
        var gate = DeliveryGates.Sources(DeliveryGates.KeepFiles, checks);
        var access = AdminBindings.DeclaredAndBound(AdminBindings.Settings(teamSpace => allowed.GetValueOrDefault(teamSpace, AllowedRepositories.None())));
        retrieveRepositoryContract = new RetrieveRepositoryContractUseCase(repositories, access, Contributor.OfTheTeam);
        inspectContract = new InspectContractUseCase(contractReader);
        generateExamples = ContractExampleProposals.Of(new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())), contractReader, new DisplayNameWriter(),
            AlgorithmCatalog.Of([]), new SeededDrawSource());
        acceptItem = new AcceptItemUseCase(proposals.ToChange(), proposals, journal, new FixedDecisionClock());
        editDescription = new EditPullRequestDescriptionUseCase(proposals.ToChange(), proposals);
        TeamSpaceRepositoryOwners owners = new(new ListedBindings(bindings));
        openPullRequest = TraceDoubles.OpenPullRequest(proposals, proposals, gate, forge, access, new ProposalRepositoryOwners(owners),
            TraceDoubles.Journals(journal, new FixedDecisionClock()));
        retrieveOpened = TraceDoubles.RetrieveOpenedPullRequest(proposals, journal);
        var repositoryOwners = new TeamRepositoryOwners(owners);
        var repositoryGeneration = new ExampleGenerationSourceReader(
            new ExampleGenerationReads(new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())), contractReader,
                new DisplayNameWriter(), new SeededDrawSource(), AlgorithmCatalog.Of([])),
            new ExampleOwnershipReads(new OwnedApis(microcks, repositoryOwners, contractReader), repositoryOwners, access, repositories, microcks),
            new UnreadScenarioLinks());
        proposeRepositoryExamples = new ProposeRepositoryContractExamplesUseCase(repositoryGeneration, new NoGapAnswers(), Contributor.OfTheTeam);
        teamFolder.Configure(Payments, "4211");
    }

    // S1_Karim déclare le contrat openapi.yaml de payments/order-api comme source et Foundry affiche ses opérations
    [Given(@"^le contrat OpenAPI « ([^»]+) » d'Order API 1.3 avec (\d+) opérations sur la branche « ([^»]+) » du dépôt GitHub « ([^»]+) »$")]
    public void AContractOnABranch(string path, int count, string branch, string repository)
    {
        ContractDocument contract = new(path, "contrat Order API 1.3 de " + repository);
        repositories.Put(ContractLocation.Of(Forge.GitHub, repository, branch, path), contract);
        contractReader.Prepare(path, ContractMother.RestContract(OrderApi.DisplayName(), OrderOperations));
        Assert.Equal(count, OrderOperations.Length);
    }

    [When(@"^Karim déclare le fichier « ([^»]+) » de la branche « ([^»]+) » du dépôt « ([^»]+) » comme source$")]
    public async Task KarimDeclaresTheFile(string path, string branch, string repository)
    {
        read = await retrieveRepositoryContract.HandleAsync(new RetrieveRepositoryContractQuery(Payments, ContractLocation.Of(Forge.GitHub, repository, branch, path)), TestContext.Current.CancellationToken);
        overview = await inspectContract.HandleAsync(new InspectContractQuery(read), TestContext.Current.CancellationToken);
    }

    // S5_Claire, d'une autre équipe, ne lit pas le contrat du dépôt de l'équipe de Karim
    [When(@"^Claire, de l'équipe « ([^»]+) », déclare le fichier « ([^»]+) » de la branche « ([^»]+) » du dépôt « ([^»]+) » comme source$")]
    public async Task AnotherTeamDeclaresTheFile(string team, string path, string branch, string repository)
    {
        try
        {
            read = await retrieveRepositoryContract.HandleAsync(new RetrieveRepositoryContractQuery(new TeamSpaceId(team),
                ContractLocation.Of(Forge.GitHub, repository, branch, path)), TestContext.Current.CancellationToken);
        }
        catch (RepositoryContractNotFoundException notFound)
        {
            refusal = notFound;
        }
    }

    [Then("^le contrat n'est pas trouvé, comme un fichier absent$")]
    public void TheContractIsNotFound()
    {
        Assert.IsType<RepositoryContractNotFoundException>(refusal);
        Assert.Null(read);
    }

    [Then("^le dépôt n'est pas lu$")]
    public void TheRepositoryIsNotRead() => Assert.Equal(0, repositories.Reads);

    // S6_Karim n'ouvre pas de PR dans un dépôt que son équipe n'a pas autorisé
    [Then("^le dépôt n'est pas atteint, comme un dépôt où la GitHub App n'est pas installée$")]
    public void TheRepositoryIsNotReached() => Assert.IsType<ForgeRepositoryNotFoundException>(refusal);

    [Then("^la proposition n'est pas validée$")]
    public async Task TheProposalIsNotApproved() =>
        Assert.False((await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new RetrieveProposalQuery(Proposal, Payments), TestContext.Current.CancellationToken)).Approved);

    [Then(@"^Foundry affiche les (\d+) opérations d'Order API 1.3 lues dans le dépôt$")]
    public void FoundryShowsTheOperations(int count)
    {
        Assert.NotNull(overview);
        Assert.Equal("Order API", overview.ApiName);
        Assert.Equal("1.3", overview.ApiVersion);
        Assert.Equal(count, overview.Operations.Count);
        Assert.Equal(OrderOperations, overview.Operations);
    }

    [Then("la génération part du contrat lu dans le dépôt")]
    public async Task TheGenerationStartsFromTheContractRead()
    {
        await generateExamples.HandleAsync(new GenerateExamplesQuery(Proposal.Value, Payments, read!), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        var review = await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new RetrieveProposalQuery(Proposal, Payments), TestContext.Current.CancellationToken);
        Assert.Equal(OrderApi, review.Subject.Api);
        Assert.Equal(OrderOperations, review.Items.Select(item => item.Key.Operation).Distinct());
    }

    // S2_Karim ouvre la PR d'une proposition relue et une branche dédiée la porte avec le titre et la description relus
    [Given("^une proposition relue d'« Order API 1.3 » dont les contrôles sont au vert$")]
    public async Task AReviewedProposalWithGreenChecks() => await SubmitAndReview("apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n");

    [Given("^la description de PR relue « ([^»]+) » avec le texte « ([^»]+) »$")]
    public async Task TheReviewedDescription(string title, string body) =>
        await editDescription.HandleAsync(new EditPullRequestDescriptionCommand(Proposal, Payments, title, body), TestContext.Current.CancellationToken);

    [When("^Karim (?:ouvre|tente d'ouvrir) la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")]
    public async Task KarimOpensThePullRequest(string @base, string repository)
    {
        try
        {
            await openPullRequest.HandleAsync(new OpenPullRequestCommand(Proposal, Payments, RepositoryBranch.Of(Forge.GitHub, repository, @base),
                new Reviewer("Karim")), TestContext.Current.CancellationToken);
            opened = await retrieveOpened.HandleAsync(new RetrieveOpenedPullRequestQuery(Proposal, Payments), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is DeliveryBlockedException or ForgePermissionMissingException
            or ForgeRepositoryNotFoundException or RepositoryOwnedByAnotherTeamException)
        {
            refusal = refused;
        }
    }

    [Then("^la branche « ([^»]+) », propre à la proposition, est créée depuis « ([^»]+) » avec le fichier « ([^»]+) »$")]
    public void TheBranchIsCreated(string branch, string @base, string file)
    {
        Assert.NotNull(opened);
        Assert.Equal(new BranchName(branch), opened.Branch);
        var delivery = OnlyDelivery();
        Assert.Equal(new BranchName(branch), delivery.Branch());
        Assert.Equal(new BranchName(@base), delivery.Base().Branch);
        Assert.Equal([file], delivery.Files().Paths());
    }

    [Then("^la PR « ([^»]+) » est ouverte avec la description « ([^»]+) »$")]
    public void ThePullRequestCarriesTheReviewedText(string title, string body)
    {
        var delivery = OnlyDelivery();
        Assert.Equal(title, delivery.Description().Title.Value);
        Assert.Equal(body, delivery.Description().Body.Value);
    }

    // S3_Karim ne peut pas ouvrir la PR quand le fichier APIExamples est invalide
    [Given("^une proposition relue d'« Order API 1.3 » dont le fichier APIExamples « ([^»]+) » contient la propriété inconnue « ([^»]+) » à sa racine$")]
    public async Task AReviewedProposalWithAnUnknownProperty(string path, string property)
    {
        checks.Finds(DeliveryCheck.ApiExamplesValid, new CheckFinding(FindingReason.UnknownProperty, path, property));
        await SubmitAndReview(property + ": relu par Karim\nkind: APIExamples\n");
    }

    [Then("la PR n'est pas ouverte")]
    public void ThePullRequestIsNotOpened()
    {
        Assert.Null(opened);
        Assert.Empty(forge.Opened());
    }

    [Then("^le contrôle en échec « ([^»]+) » est nommé avec sa cause « ([^»]+) »$")]
    public void TheFailedCheckIsNamed(string check, string cause)
    {
        var blocked = Assert.IsType<DeliveryBlockedException>(refusal);
        Assert.Equal([Checks[check]], blocked.Failed().Select(result => result.Check));
        Assert.Equal([cause], blocked.Failed()[0].Findings.Select(finding => finding.Detail()));
    }

    // S4_Karim apprend que la GitHub App n'a pas le droit d'écrire sur le dépôt
    [Given("^une GitHub App sans la permission « ([^»]+) » sur le dépôt « ([^»]+) »$")]
    public void AGitHubAppWithoutPermission(string permission, string repository)
    {
        Assert.Equal("contents:write", permission);
        forge.WithoutContentsWrite();
    }

    [Then("^l'erreur nomme la permission manquante « ([^»]+) »$")]
    public void TheErrorNamesTheMissingPermission(string permission) =>
        Assert.Equal(permission, Assert.IsType<ForgePermissionMissingException>(refusal).Permission);

    // S7, S8, S9: the administrator's binding decides who changes a repository (API ownership rule)
    [Given("^l'administrateur lie le dépôt « ([^»]+) » à « ([^»]+) »$")]
    public void TheAdministratorBinds(string repository, string team) =>
        bindings.Add(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, repository)));

    [When("^Karim propose les exemples du fichier « ([^»]+) » de la branche « ([^»]+) » du dépôt « ([^»]+) »$")]
    public async Task KarimProposesTheExamplesOfTheRepositoryContract(string path, string branch, string repository)
    {
        try
        {
            await proposeRepositoryExamples.HandleAsync(new ProposeRepositoryContractExamplesQuery(Proposal.Value, Payments,
                ContractLocation.Of(Forge.GitHub, repository, branch, path), []), TestContext.Current.CancellationToken)
                .SubmittedIn(proposals, TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is RepositoryOwnedByAnotherTeamException or ApiOwnedByAnotherTeamException)
        {
            refusal = refused;
        }
    }

    // S11_Claire, d'une autre équipe, ne propose pas les exemples du contrat du dépôt de l'équipe de Karim
    [When("^Claire, de l'équipe « ([^»]+) », propose les exemples du fichier « ([^»]+) » de la branche « ([^»]+) » du dépôt « ([^»]+) »$")]
    public async Task AnotherTeamProposesTheExamplesOfTheRepositoryContract(string team, string path, string branch, string repository)
    {
        try
        {
            await proposeRepositoryExamples.HandleAsync(new ProposeRepositoryContractExamplesQuery(Proposal.Value, new TeamSpaceId(team),
                ContractLocation.Of(Forge.GitHub, repository, branch, path), []), TestContext.Current.CancellationToken)
                .SubmittedIn(proposals, TestContext.Current.CancellationToken);
        }
        catch (RepositoryContractNotFoundException notFound)
        {
            refusal = notFound;
        }
    }

    [Then("^aucune proposition n'est créée pour « ([^»]+) »$")]
    public void TheTeamHasNoProposal(string team) => Assert.Empty(proposals.AllIn(new TeamSpaceId(team)));

    // S10_Karim ne propose pas les exemples d'un contrat dont l'API importée dans Microcks appartient à une autre équipe
    [Given("^Microcks importe Order API 1.3 depuis le dépôt « ([^»]+) »$")]
    public void MicrocksImportsOrderApi(string repository) =>
        microcks.Import(new ImportedApi(OrderApi, [new RepositoryName(Forge.GitHub, repository)], []));

    [Then("^la demande est refusée : l'API « ([^»]+) » appartient à « ([^»]+) »$")]
    public void TheRequestIsRefusedForTheApi(string api, string team)
    {
        var refused = Assert.IsType<ApiOwnedByAnotherTeamException>(refusal);
        Assert.Equal(api, refused.Api.DisplayName());
        Assert.Equal([new TeamSpaceId(team)], refused.Owner.Teams);
    }

    [Then("^la demande est refusée : le dépôt « ([^»]+) » appartient à « ([^»]+) »$")]
    public void TheRequestIsRefused(string repository, string team)
    {
        var refused = Assert.IsType<RepositoryOwnedByAnotherTeamException>(refusal);
        Assert.Equal(new RepositoryName(Forge.GitHub, repository), refused.Repository);
        Assert.Equal([new TeamSpaceId(team)], refused.Owner.Teams);
    }

    [Then("^aucune proposition n'est créée pour Karim$")]
    public void KarimHasNoProposal() => Assert.Empty(proposals.AllIn(Payments));

    [Then("^Karim a une proposition d'Order API 1.3$")]
    public async Task KarimHasAProposal() =>
        Assert.Equal(OrderApi, (await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new RetrieveProposalQuery(Proposal, Payments), TestContext.Current.CancellationToken)).Subject.Api);

    [Then("aucune branche n'est créée")]
    public void NoBranchIsCreated()
    {
        Assert.Null(opened);
        Assert.Empty(forge.Opened());
    }

    private async Task SubmitAndReview(string examples)
    {
        await submitProposal.HandleAsync(new SubmitProposalCommand(Proposal, Payments, "Order API", "1.3", "order-api-1.3",
            [new SubmittedFile(ExamplesFile, examples)], [Nominal], [], [], [], OrderContract), TestContext.Current.CancellationToken);
        await acceptItem.HandleAsync(new AcceptItemCommand(Proposal, Payments, new ReviewItemKey(Nominal.Operation, new ItemName(Nominal.ItemName)),
            new Reviewer("Karim")), TestContext.Current.CancellationToken);
    }

    private Foundry.Domain.Proposal.PullRequestDelivery OnlyDelivery() => Assert.Single(forge.Opened());

    /// <summary>The APIExamples writer of these scenarios: the API's display name.</summary>
    private sealed class DisplayNameWriter : IApiExamplesWriterGateway
    {

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(api.DisplayName());
    }

    /// <summary>The administrator's bindings, as the scenario adds them.</summary>
    private sealed class ListedBindings(List<TeamBinding> bindings) : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => new(new RepositoryOwners(bindings));
    }

    /// <summary>Microcks as the scenario imports the APIs: none until a scenario imports one, so the ownership admits the change.</summary>
    private sealed class ServedImports : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(null);

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(imported);

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(imported);

        private readonly List<ImportedApi> imported = [];

        public void Import(ImportedApi api) => imported.Add(api);

    }
}
