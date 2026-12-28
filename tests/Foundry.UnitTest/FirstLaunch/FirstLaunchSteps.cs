// Bindings of first-launch.feature: the scenarios enter through the use cases of first launch (SetUpTeamSpaceUseCase,
// RetrieveTeamSetupUseCase, FindRepositoryContractsUseCase), with in-memory team folders, administrator bindings, setup
// journal and repository.
using Foundry.UnitTest.Authorization;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Reqnroll;

namespace Foundry.UnitTest.FirstLaunch;

[Binding]
public sealed class FirstLaunchSteps
{
    private const string Main = "main";
    private const string Pattern = "**/openapi.{yaml,json}";
    private const string Repository = "payments/order-api";

    private readonly InMemoryTeamSetups setups = new();
    private readonly InMemoryContractFiles files = new();
    private readonly InMemoryTeamBindings bindings = new();
    private readonly SetUpTeamSpaceUseCase setUp;
    private readonly RetrieveTeamSetupUseCase retrieve;
    private readonly FindRepositoryContractsUseCase find;

    private TeamSpaceId? teamSpace;
    private FoundContractsViewModel? found;

    public FirstLaunchSteps()
    {
        setUp = new SetUpTeamSpaceUseCase(setups, bindings, bindings, Contributor.OfTheTeam);
        retrieve = new RetrieveTeamSetupUseCase(setups, Contributor.OfTheTeam);
        find = new FindRepositoryContractsUseCase(files, bindings, Contributor.OfTheTeam);
    }

    [Given(@"l'administrateur a ouvert à l'espace « {word} » les dépôts GitHub « {word} »")]
    public void AdministratorBinds(string name, string scope)
    {
        bindings.Bind(new TeamSpaceId(name), new RepositoryScope(Forge.GitHub, scope));
    }

    [Given(@"l'espace « {word} » à son premier lancement")]
    public async Task FirstLaunch(string name)
    {
        teamSpace = new TeamSpaceId(name);
        Assert.True((await retrieve.RetrieveAsync(teamSpace, TestContext.Current.CancellationToken)).FirstLaunch, "the team space is at its first launch");
    }

    [Given(@"la branche « {word} » du dépôt GitHub « {word} » contient « {word} », « {word} », « {word} » et « {word} »")]
    public void BranchHolds(string branch, string repository, string first, string second, string third, string fourth)
    {
        files.Hold(Branch(repository, branch), [first, second, third, fourth]);
    }

    [When(@"Nadia renseigne les contrats « {word} » du dépôt « {word} » et la livraison « {word} »")]
    public async Task FillsContractsAndDelivery(string pattern, string repository, string delivery)
    {
        found = await find.FindAsync(new FindRepositoryContractsQuery(teamSpace!, Branch(repository, Main), new ContractFilePattern(pattern)), TestContext.Current.CancellationToken);
        await Finish(repository, pattern, delivery);
    }

    [When(@"Nadia termine le premier lancement en ignorant l'étape Microcks")]
    public async Task FinishesWithoutMicrocks()
    {
        await Finish(Repository, Pattern, "pull-requests");
    }

    [When(@"Nadia termine le premier lancement avec la livraison « {word} » et l'IA « aucune »")]
    public async Task FinishesWithDeliveryAndNoAi(string delivery)
    {
        await Finish(Repository, Pattern, delivery);
    }

    [Then(@"{int} contrats sont trouvés dans « {word} »")]
    public void ContractsFound(int count, string repository)
    {
        Assert.NotNull(found);
        Assert.Equal(count, found.Count);
        Assert.Equal(["orders/openapi.yaml", "refunds/openapi.json", "openapi.yaml"], found.Paths);
    }

    [Then(@"l'espace « {word} » est opérationnel, sans premier lancement à refaire")]
    public async Task Operational(string name)
    {
        var overview = await Overview(name);
        Assert.Equal([$"{name} nadia {Repository}"], bindings.Journaled());
        Assert.False(overview.FirstLaunch);
        Assert.Equal(Repository, overview.Repository);
        Assert.Equal(Pattern, overview.ContractFiles);
        Assert.Equal("pull-requests", overview.Delivery);
    }

    [Then(@"le bandeau « Working without Microcks » est indiqué pour l'espace « {word} »")]
    public async Task WithoutMicrocks(string name)
    {
        var overview = await Overview(name);
        Assert.False(overview.FirstLaunch);
        Assert.True(overview.WithoutMicrocks, "the space works without Microcks");
    }

    [Then(@"aucune installation d'application GitHub n'est demandée pour l'espace « {word} »")]
    public async Task NoGitHubApp(string name)
    {
        var overview = await Overview(name);
        Assert.Equal("zip", overview.Delivery);
        Assert.False(overview.GitHubAppRequired, "ZIP only asks for no GitHub App");
    }

    [Then(@"l'accueil de l'espace « {word} » n'annonce ni le bandeau « Working without Microcks » ni d'application GitHub à installer")]
    public async Task NothingAnnouncedBeforeAnyChoice(string name)
    {
        var overview = await Overview(name);
        Assert.Equal((true, (string?)null, false, false), (overview.FirstLaunch, overview.Delivery, overview.WithoutMicrocks, overview.GitHubAppRequired));
    }

    [Then(@"l'espace « {word} » génère sans IA")]
    public async Task GeneratesWithoutAi(string name)
    {
        Assert.Equal("none", (await Overview(name)).Ai);
    }

    private static RepositoryBranch Branch(string repository, string branch) =>
        new(new RepositoryName(Forge.GitHub, repository), new BranchName(branch));

    private async Task Finish(string repository, string pattern, string delivery)
    {
        var setup = new TeamSetup(
            new ContractSource(new RepositoryName(Forge.GitHub, repository), new ContractFilePattern(pattern)),
            new DeliveryPlan(DeliveryChannel.Named(delivery), null));
        await setUp.SetUpAsync(new SetUpTeamSpaceCommand(teamSpace!, new SetupAuthor("nadia"), setup), TestContext.Current.CancellationToken);
    }

    private Task<SetupOverviewViewModel> Overview(string name) => retrieve.RetrieveAsync(new TeamSpaceId(name), TestContext.Current.CancellationToken);
}
