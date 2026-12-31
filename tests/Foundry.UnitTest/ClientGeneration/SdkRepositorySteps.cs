using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ClientGeneration.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

// Bindings of sdk-repository.feature: the gift of an SDK repository to Foundry (EP-007), at the use-case level.
// GiveSdkRepositoryUseCase keeps the repositories in the real FileSdkRepositories of a folder of its own; the forge is a
// double that answers the rights of the application's installation and the root of the repository, and only reads. The
// GitHub reader itself, against GitHub simulated by Microcks, and the refusal as ProblemDetails, are Foundry.IntegrationTest.

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "sdk-repository")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class SdkRepositorySteps : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sdk-repositories-").FullName;
    private readonly ReadingForge forge = new();
    private readonly PassTime clock = new();
    private Exception? refusal;
    private Exception? listing;

    private FileSdkRepositories Store => new(folder);

    private PipelineTrustJournal Trust => new(new FilePipelineTrustLines(folder));

    private AccessSdkPipelineRevocations Revocations => new(new RevokedSdkPipelines(Trust));

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Given(@"^le dépôt vide ([\w/.-]+), où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture$")]
    public void AnEmptyRepository(string repository) => forge.Install(repository, ["contents", "pull_requests", "workflows"], []);

    [Given(@"^le dépôt ([\w/.-]+), où l'application de Foundry est installée avec contents et pull_requests en écriture$")]
    public void ARepositoryWithoutWorkflows(string repository) => forge.Install(repository, ["contents", "pull_requests"], []);

    [Given(@"^le dépôt ([\w/.-]+) contenant (.+), où l'application de Foundry est installée avec contents, pull_requests et workflows en écriture$")]
    public void ARepositoryHolding(string repository, string content) => forge.Install(repository, ["contents", "pull_requests", "workflows"],
        [.. content.Split(", ").Select(name => name.EndsWith('/') ? new RootEntry(name.TrimEnd('/'), true) : new RootEntry(name, false))]);

    [Given(@"^le dépôt Azure Repos vide ([\w/.-]+), où l'identité de Foundry a tous les droits$")]
    public void AnEmptyAzureRepository(string repository) => forge.Grant(repository, AzureDevOpsRight.SdkNeeds);

    [Given(@"^le dépôt Azure Repos vide ([\w/.-]+), où il manque à l'identité de Foundry (.+)$")]
    public void AnAzureRepositoryWithoutRights(string repository, string missing) => forge.Grant(repository, AzureDevOpsRight.SdkNeeds.Except(missing.Split(", ")));

    [Given(@"^Azure DevOps répond aussi à ([\w/.-]+) pour ([\w/.-]+)$")]
    public void AlsoAnswersTo(string written, string repository) => forge.AnswerAlsoTo(written, repository);

    [Given(@"^le dépôt Azure Repos ([\w/.-]+) enregistré comme dépôt SDK \.NET d'([\w-]+)$")]
    public Task AnAzureRepositoryAlreadyGiven(string repository, string api) =>
        GiveAsync(SignedInUser.Administrator(), new RepositoryName(Forge.AzureDevOps, repository), api);

    [Given(@"^aucun dépôt Azure Repos visible de l'identité de Foundry$")]
    public void NoAzureRepository() => Assert.Empty(forge.Calls);

    [Given(@"^le dépôt ([\w/.-]+), où l'application de Foundry n'est pas installée$")]
    public void ARepositoryWithoutTheApplication(string repository) => _ = repository;

    [Given(@"^l'API ([\w-]+) sans dépôt SDK$")]
    public async Task AnApiWithoutSdkRepository(string api) => Assert.Empty(await ReadAsync(api));

    [Given(@"^([\w/.-]+) enregistré comme dépôt SDK \.NET d'([\w-]+)$")]
    public Task AlreadyGiven(string repository, string api) => GiveAsync(SignedInUser.Administrator(), repository, api);

    [When(@"^Thomas donne ([\w/.-]+) comme dépôt SDK \.NET d'([\w-]+)$")]
    public async Task ThomasGives(string repository, string api) => refusal = await Record.ExceptionAsync(() => GiveAsync(SignedInUser.Administrator(), repository, api));

    [Given(@"^([\w/.-]+) a reçu depuis le code du SDK$")]
    public void Filled(string repository) => forge.Install(repository, ["contents", "pull_requests", "workflows"], [new RootEntry("src", true)]);

    [When(@"^Thomas donne ([\w/.-]+) comme dépôt SDK \.NET d'([\w-]+) une heure plus tard$")]
    public Task ThomasGivesLater(string repository, string api)
    {
        clock.Now = clock.Now.AddHours(1);
        return ThomasGives(repository, api);
    }

    [When(@"^Inès révoque le pipeline de ([\w/.-]+) pour ([\w-]+) une heure plus tard$")]
    public Task InesRevokes(string repository, string api)
    {
        clock.Now = clock.Now.AddHours(1);
        return Trust.RecordAsync(new RoleDecisionId(Guid.NewGuid()), _ => new PipelineDecision(
            new PipelineChange(new PipelineAccess(new ApiName(api), Named(repository)), null), new RoleTrace("Inès", clock.Now)), TestContext.Current.CancellationToken);
    }

    [Then(@"^la CI de ([\w/.-]+) (est|n'est pas) de confiance$")]
    public async Task IsTrusted(string repository, string state)
    {
        var given = Assert.Single((await Store.ReadAsync(TestContext.Current.CancellationToken)).All);
        Assert.Equal(repository, given.Repository.Value);
        Assert.Equal(state != "est", await Revocations.IsRevokedAsync(given, TestContext.Current.CancellationToken));
    }

    [Then(@"^les pipelines de confiance montrent ([\w/.-]+) pour ([\w-]+), ajouté par Thomas une heure plus tôt$")]
    public async Task TrustedSince(string repository, string api) => Assert.Equal(
        [new GivenSdkRepository(new ApiName(api), Named(repository), "Thomas", clock.Now.AddHours(-1))], await new GivenSdkRepositories(Store).ReadAsync(TestContext.Current.CancellationToken));

    [When(@"^Thomas donne le dépôt Azure Repos ([\w/.-]+) comme dépôt SDK \.NET d'([\w-]+)$")]
    public async Task ThomasGivesAnAzureRepository(string repository, string api) =>
        refusal = await Record.ExceptionAsync(() => GiveAsync(SignedInUser.Administrator(), new RepositoryName(Forge.AzureDevOps, repository), api));

    [When(@"^Inès, membre de payments-team sans rôle d'administrateur, donne ([\w/.-]+) comme dépôt SDK \.NET d'([\w-]+)$")]
    public async Task InesGives(string repository, string api)
    {
        var ines = SignedInUser.MemberOf("payments-team");
        refusal = await Record.ExceptionAsync(() => GiveAsync(ines, repository, api));
        listing = await Record.ExceptionAsync(() => new ListSdkRepositoriesUseCase(ines, Store).HandleAsync(new ListSdkRepositoriesQuery(), TestContext.Current.CancellationToken));
    }

    [When(@"^Thomas donne ([\w/.-]+) comme dépôt SDK (Python|Java) d'([\w-]+)$")]
    public async Task ThomasGivesInAnotherLanguage(string repository, string language, string api) =>
        refusal = await Record.ExceptionAsync(() => GiveAsync(SignedInUser.Administrator(), Named(repository), new SdkTarget(new ApiName(api), SdkLanguages.Named(language))));

    [When(@"^Thomas donne le dépôt Azure Repos ([\w/.-]+) comme dépôt SDK (Python|Java) d'([\w-]+)$")]
    public async Task ThomasGivesAnAzureRepositoryInAnotherLanguage(string repository, string language, string api) =>
        refusal = await Record.ExceptionAsync(() => GiveAsync(SignedInUser.Administrator(), new RepositoryName(Forge.AzureDevOps, repository), new SdkTarget(new ApiName(api), SdkLanguages.Named(language))));

    [Then(@"^l'onglet « SDK » d'([\w-]+) montre aussi (Python|Java) à initialiser dans ([\w/.-]+)$")]
    public async Task TheSdkTabShowsTheOtherLanguageToo(string api, string language, string repository)
    {
        Assert.Null(refusal);
        Assert.Equal([("csharp", SdkRepositoryViewModel.ToInitialize), (SdkLanguages.Named(language).Value, SdkRepositoryViewModel.ToInitialize)], (await ReadAsync(api)).Select(shown => (shown.Language, shown.State)));
        Assert.Equal(repository, (await ReadAsync(api))[1].Repository);
    }

    [Then(@"^Foundry refuse : pas encore de dépôt SDK (Python|Java) sur Azure DevOps$")]
    public void RefusedOnThatForge(string language)
    {
        var refused = Assert.IsType<SdkLanguageNotOnForgeException>(refusal);
        Assert.Equal((SdkLanguages.Named(language), Forge.AzureDevOps), (refused.Language, refused.Forge));
        Assert.Empty(forge.Calls);
    }

    [Then(@"^le dépôt ([\w/.-]+) est enregistré pour ([\w-]+) et \.NET$")]
    public async Task IsRecorded(string repository, string api)
    {
        Assert.Null(refusal);
        Assert.Equal([new SdkRepositoryViewModel(api, "csharp", "github", repository, "toInitialize")],
            await new ListSdkRepositoriesUseCase(SignedInUser.Administrator(), Store).HandleAsync(new ListSdkRepositoriesQuery(), TestContext.Current.CancellationToken));
    }

    [Then(@"^le dépôt ([\w/.-]+) est enregistré pour ([\w-]+) et \.NET, une seule fois$")]
    public Task IsRecordedOnce(string repository, string api) => IsRecorded(repository, api);

    [Then(@"^l'onglet « SDK » d'([\w-]+) montre \.NET à initialiser dans ([\w/.-]+)$")]
    public async Task TheSdkTabShows(string api, string repository) =>
        Assert.Equal([new SdkRepositoryViewModel(api, "csharp", "github", repository, SdkRepositoryViewModel.ToInitialize) { Address = NeverInitialised.Address(repository) }], await ReadAsync(api));

    [Then(@"^le dépôt Azure Repos ([\w/.-]+) est enregistré pour ([\w-]+) et \.NET, à initialiser$")]
    public async Task TheAzureRepositoryIsRecorded(string repository, string api)
    {
        Assert.Null(refusal);
        var shown = Assert.Single(await ReadAsync(api));
        Assert.Equal(("azure-devops", repository, SdkRepositoryViewModel.ToInitialize), (shown.Forge, shown.Repository, shown.State));
    }

    [Then(@"^les pipelines de confiance montrent ([\w/.-]+) pour ([\w-]+), ajouté par Thomas à l'instant$")]
    public async Task TrustedFrom(string repository, string api) =>
        Assert.Equal([new GivenSdkRepository(new ApiName(api), Named(repository), "Thomas", clock.Now)], await new GivenSdkRepositories(Store).ReadAsync(TestContext.Current.CancellationToken));

    [Then(@"^les pipelines de confiance montrent le dépôt Azure Repos ([\w/.-]+) pour ([\w-]+), ajouté par Thomas à l'instant$")]
    public async Task AzureRepositoryTrusted(string repository, string api) => Assert.Equal([new GivenSdkRepository(new ApiName(api), new RepositoryName(Forge.AzureDevOps, repository), "Thomas", clock.Now)],
        await new GivenSdkRepositories(Store).ReadAsync(TestContext.Current.CancellationToken));

    [Then(@"^aucun dépôt n'a été créé par Foundry$")]
    public void NoRepositoryWasCreated() => Assert.All(forge.Calls, call => Assert.StartsWith("read ", call, StringComparison.Ordinal));

    [Then(@"^la forge n'a pas été interrogée$")]
    public void TheForgeWasNotAsked() => Assert.Empty(forge.Calls);

    [Then(@"^Foundry refuse avec le message « (.+) »$")]
    public void RefusedWith(string message) => Assert.Equal(message, MessageOf(refusal));

    [Then(@"^Foundry refuse en indiquant que ce dépôt est déjà le dépôt SDK \.NET d'([\w-]+)$")]
    public void RefusedAsGiven(string api)
    {
        var given = Assert.IsType<SdkRepositoryAlreadyGivenException>(refusal);
        Assert.Equal(new SdkTarget(new ApiName(api), ClientLanguage.CSharp), given.Holder);
    }

    [Then(@"^Foundry la refuse : seul un administrateur de l'instance peut le faire$")]
    public void RefusedAsNoAdministrator() => Assert.IsType<NotAnAdministratorException>(refusal);

    [Then(@"^elle ne lit pas les dépôts SDK de l'administration$")]
    public void CannotListThem() => Assert.IsType<NotAnAdministratorException>(listing);

    [Then(@"^rien n'est enregistré$")]
    public async Task NothingIsRecorded() => Assert.Empty((await Store.ReadAsync(TestContext.Current.CancellationToken)).All);

    [Then(@"^rien n'est enregistré pour ([\w-]+)$")]
    public async Task NothingIsRecordedFor(string api) => Assert.Empty(await ReadAsync(api));

    private Task GiveAsync(IUserAuthorization user, string repository, string api) => GiveAsync(user, Named(repository), api);

    private Task GiveAsync(IUserAuthorization user, RepositoryName repository, string api) => GiveAsync(user, repository, new SdkTarget(new ApiName(api), ClientLanguage.CSharp));

    private Task GiveAsync(IUserAuthorization user, RepositoryName repository, SdkTarget target) =>
        new GiveSdkRepositoryUseCase(user, forge, Store, new SdkGiftSources(OfferedLanguages.All, Revocations, CataloguedApis.Named("acme-payments", "acme-orders")), clock).HandleAsync(
            new GiveSdkRepositoryCommand(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(target, repository), "Thomas"),
            TestContext.Current.CancellationToken);

    private Task<IReadOnlyList<SdkRepositoryViewModel>> ReadAsync(string api) =>
        new ReadApiSdkRepositoriesUseCase(Store, new CatalogueSdkApiSightings(new SeenApis(new KeptCatalogue()), new ContractsInForce(new KeptCatalogue(), null!, null)), SignedInUser.MemberOf("payments-team"),
            NeverInitialised.Repositories, NeverInitialised.Repositories).HandleAsync(new ReadApiSdkRepositoriesQuery(new ApiName(api)), TestContext.Current.CancellationToken);

    private static RepositoryName Named(string repository) => new(Forge.GitHub, repository);

    /// <summary>The refusal as the HTTP API writes it in French: its reason, with its parameters, the items of a list joined.</summary>
    private static string MessageOf(Exception? refused)
    {
        var messages = MessageBundle.For(Language.French);
        return refused switch
        {
            SdkRepositoryRightMissingException missing => messages.Text(SdkRepositoryRightMissingException.Reason, string.Join(", ", missing.Missing.Select(right => messages.TextOr("sdk.right." + right, right)))),
            SdkRepositoryNotEmptyException filled => messages.Text(SdkRepositoryNotEmptyException.Reason, string.Join(", ", filled.Extra)),
            SdkRepositoryNotReachableException absent => messages.Text(absent.Code, absent.Repository.Value),
            SdkApiUnknownException unknown => messages.Text(unknown.Message),
            _ => refused?.ToString() ?? "(accepted)",
        };
    }

    /// <summary>A forge that only answers what the application's installations hold, and records each read.</summary>
    private sealed class ReadingForge : ISdkRepositoryForgesGateway
    {
        private readonly Dictionary<RepositoryName, (ForgeRights Rights, RootEntry[] Root)> installed = [];
        private readonly Dictionary<RepositoryName, RepositoryName> aliases = [];

        public List<string> Calls { get; } = [];

        public void Install(string repository, string[] writes, RootEntry[] root) => installed[Named(repository)] = (new ForgeRights(writes), root);

        public void Grant(string repository, IEnumerable<string> rights) =>
            installed[new RepositoryName(Forge.AzureDevOps, repository)] = (ForgeRights.OnAzureDevOps(rights), []);

        /// <summary>Azure DevOps answers to a repository written in another case, or by its id.</summary>
        public void AnswerAlsoTo(string written, string repository) =>
            aliases[new RepositoryName(Forge.AzureDevOps, written)] = new RepositoryName(Forge.AzureDevOps, repository);

        public Task<RepositoryName?> NameOfAsync(RepositoryName repository, CancellationToken cancellationToken)
        {
            Calls.Add("read name " + repository.Value);
            var named = aliases.GetValueOrDefault(repository, repository);
            return Task.FromResult(installed.ContainsKey(named) ? named : null);
        }

        public Task<ForgeRights?> RightsOnAsync(RepositoryName repository, CancellationToken cancellationToken)
        {
            Calls.Add("read rights " + repository.Value);
            return Task.FromResult(installed.TryGetValue(repository, out var found) ? found.Rights : null);
        }

        public Task<RepositoryRoot> RootOfAsync(RepositoryName repository, CancellationToken cancellationToken)
        {
            Calls.Add("read root " + repository.Value);
            return Task.FromResult(new RepositoryRoot(installed[repository].Root));
        }
    }
}
