// Bindings of offered-languages.feature: the languages the administrator of an instance offers its typed clients in (FR-410,
// FR-411), at the use-case level, read from the real setting. The host that does not start and the command line against an
// instance are Foundry.IntegrationTest (ClientGeneration/OfferedLanguagesTests).
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.Authorization;
using Microsoft.Extensions.Configuration;
using Reqnroll;

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "offered-languages")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class OfferedLanguagesSteps
{

    private readonly Dictionary<string, string?> settings = [];
    private readonly AcmeInstance instance = new();
    private IReadOnlyList<string> shown = [];
    private ApiClientPlanViewModel? plan;
    private SdkRepositoryViewModel? tab;
    private Exception? refusal;
    private SdkRepository given = In(".NET");

    private OfferedLanguages Offered => OfferedLanguagesSetting.Of(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());

    [Given(@"^Nadia ne règle pas la liste des langages$")]
    public void NothingSet() => settings.Clear();

    [Given(@"^Nadia règle la liste des langages sur « ([^»]*) »$")]
    public void TheListIs(string list) => settings["FOUNDRY_CLIENTS_LANGUAGES"] = list;

    [Given(@"^le dépôt SDK (\.NET|Python|Java) d'acme-payments est donné à Foundry$")]
    public void TheRepositoryIsGiven(string language)
    {
        given = In(language);
        instance.Kept = new SdkRepositories([given]);
    }

    [Given(@"^la confiance de son pipeline a été retirée$")]
    public void ItsPipelineIsRevoked() => instance.Revoked = true;

    [When(@"^Karim ouvre l'onglet « SDK » d'acme-payments$")]
    public void KarimOpensTheTab() =>
        shown = [.. new ReadClientGeneratorUseCase(new PinnedKiota(), new PublishedKiotaProof(_ => null), Offered, TimeSpan.FromDays(7), TimeProvider.System)
            .Handle(new ReadClientGeneratorQuery()).Languages.Select(language => language.Language)];

    [When(@"^Karim (demande un client|met à jour son client) d'acme-payments en « ([^»]+) »$")]
    public Task KarimAsksForAClient(string asked, string language)
    {
        instance.Languages = Offered;
        return AttemptAsync(async token => plan = await new PlanApiClientUseCase(new PinnedKiota(), instance, instance, instance, instance)
            .HandleAsync(new PlanApiClientQuery(new ApiName("acme-payments"), language) { Update = asked == "met à jour son client" }, token));
    }

    [When(@"^Nadia démarre Foundry$")]
    public void NadiaStartsFoundry() => refusal = Record.Exception(() => Offered);

    [When(@"^Nadia donne le dépôt SDK (\.NET|Python|Java) d'acme-payments$")]
    public Task NadiaGivesTheRepository(string language)
    {
        given = In(language);
        return AttemptAsync(token => new GiveSdkRepositoryUseCase(SignedInUser.Administrator(), instance, instance, new SdkGiftSources(Offered, instance, CataloguedApis.Named("acme-payments")), TimeProvider.System)
            .HandleAsync(new GiveSdkRepositoryCommand(new SdkRepositoryId(Guid.NewGuid()), given, "Nadia"), token));
    }

    [When(@"^Lina initialise le dépôt SDK (\.NET|Python|Java) d'acme-payments$")]
    public Task LinaInitialisesTheRepository(string language)
    {
        TheRepositoryIsGiven(language);
        instance.Languages = Offered;
        return AttemptAsync(token => new InitialiseSdkRepositoryUseCase(SignedInUser.MemberOf("payments-team"), instance, instance, instance, instance)
            .HandleAsync(new InitialiseSdkRepositoryCommand(new SdkInitialisationId(Guid.NewGuid()), given.Target), token));
    }

    [When(@"^Lina de payments-team ouvre l'onglet « SDK » d'acme-payments$")]
    public async Task LinaOpensTheTab()
    {
        instance.Languages = Offered;
        tab = Assert.Single(await new ReadApiSdkRepositoriesUseCase(instance, instance, SignedInUser.MemberOf("payments-team"), instance, instance)
            .HandleAsync(new ReadApiSdkRepositoriesQuery(given.Target.Api), TestContext.Current.CancellationToken));
    }

    [Then(@"^les langages proposés sont « ([^»]+) »$")]
    public void TheLanguagesAre(string languages) => Assert.Equal(languages, string.Join(", ", shown));

    [Then(@"^le client est préparé en « ([^»]+) »$")]
    public void TheClientIsPlannedIn(string language) => Assert.Equal((null, language), (refusal, plan?.Language));

    [Then(@"^(?:il lit|Foundry refuse :) « ([^»]+) »$")]
    public void IsRefusedWith(string message)
    {
        var refused = Assert.IsType<ClientLanguageNotOfferedException>(refusal);
        Assert.Equal(message, MessageBundle.For(Language.French).Text(ClientLanguageNotOfferedException.Reason, refused.Language.Value, refused.Offered));
    }

    [Then(@"^aucun contrat n'a été lu$")]
    public void NoContractWasRead() => Assert.False(instance.ContractRead);

    [Then(@"^Foundry ne démarre pas$")]
    public void FoundryDoesNotStart() => Assert.IsType<InvalidOperationException>(refusal);

    [Then(@"^le message nomme « ([^»]+) », « ([^»]+) » et « ([^»]+) »$")]
    public void TheMessageNames(string setting, string wrong, string possible) =>
        Assert.All([setting, wrong, possible], named => Assert.Contains(named, refusal!.Message, StringComparison.Ordinal));

    [Then(@"^l'onglet montre le dépôt, (avec|sans) de quoi l'initialiser$")]
    public void TheTabShowsTheRepository(string offered) => Assert.Equal(offered == "avec", tab!.Initializable);

    [Then(@"^le dépôt est de nouveau donné$")]
    public void TheRepositoryIsGivenAgain() => Assert.Equal((null, true), (refusal, instance.GivenAgain));

    private static SdkRepository In(string language) =>
        new(new SdkTarget(new ApiName("acme-payments"), SdkLanguages.Named(language)), new RepositoryName(Forge.GitHub, "payments-team/acme-payments-sdk-" + language.TrimStart('.').ToLowerInvariant()));

    private async Task AttemptAsync(Func<CancellationToken, Task> attempt) =>
        refusal = await Record.ExceptionAsync(() => attempt(TestContext.Current.CancellationToken));

    /// <summary>
    /// Acme's instance and what surrounds it: acme-payments of payments-team, its contract, a repository of its forge still to
    /// initialise, and Kiota as Foundry pins it. What no scenario may reach is not supported.
    /// </summary>
    private sealed class AcmeInstance : IClientContractsGateway, IInstalledClientGeneratorGateway, IClientLocksGateway, IGoModulesGateway, ISdkRepositoryWriterGateway,
        ISdkRepositoryForgesGateway, ISdkPipelineRevocations, ISdkInitialisationSources, ISdkProjectsGateway, ISdkInitialisationsGateway, ISdkApiSightingsGateway
    {
        public OfferedLanguages Languages { get; set; } = OfferedLanguages.All;

        public SdkRepositories Kept { get; set; } = SdkRepositories.None;

        public bool Revoked { get; set; }

        public bool ContractRead { get; private set; }

        public bool GivenAgain { get; private set; }

        public Task<OfferedLanguages> OfferedAsync(CancellationToken cancellationToken) => Task.FromResult(Languages);

        public OfferedLanguages Offered() => Languages;

        public Task<ServedClientContract?> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken)
        {
            ContractRead = true;
            return Task.FromResult<ServedClientContract?>(new ServedClientContract(ApiIdentity.Of(api.Value, "2.3.0"), "openapi: 3.0.3", new ClientOperations([])));
        }

        public PinnedGenerator Generator() => new PinnedKiota().Generator();

        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) => Task.FromResult<GeneratorVersion?>(Generator().Version);

        public Task<GeneratorVersion?> InstalledAsync(CancellationToken cancellationToken) => VersionAsync(cancellationToken);

        public Task<ClientLock?> LockOfAsync(ClientName client, CancellationToken cancellationToken) => Task.FromResult<ClientLock?>(null);

        public Task<GoModule?> ModuleAsync(CancellationToken cancellationToken) => Task.FromResult<GoModule?>(null);

        public Task<SdkRepositories> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Kept);

        public Task GiveAgainAsync(SdkRepositoryId id, SdkRepository repository, CancellationToken cancellationToken)
        {
            GivenAgain = true;
            return Task.CompletedTask;
        }

        public Task<RepositoryName?> NameOfAsync(RepositoryName repository, CancellationToken cancellationToken) => Task.FromResult<RepositoryName?>(repository);

        public Task<bool> IsRevokedAsync(SdkRepository given, CancellationToken cancellationToken) => Task.FromResult(Revoked);

        public Task<TeamSpaceId?> OwnerTeamOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
            Task.FromResult<TeamSpaceId?>(new TeamSpaceId("payments-team"));

        public Task<bool> SeesAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<ApiVersion?> VersionInForceAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult<ApiVersion?>(new ApiVersion("2.3.0"));

        public Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken) => Task.FromResult(SdkRepositoryState.ToInitialize);

        public Uri AddressOf(RepositoryName repository) => new("https://github.com/" + repository.Value);

        public Task RecordAsync(SdkRepositoryId id, SdkRepository repository, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ForgeRights?> RightsOnAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<RepositoryRoot> RootOfAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SdkContract> ContractOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SdkFiles> GeneratedAsync(SdkProject project, SdkContract contract, CancellationToken cancellationToken) => throw new NotSupportedException();

        public SdkFiles CreatedOnce(SdkProject project, SdkContract contract, Forge forge) => throw new NotSupportedException();

        public Task OpenAsync(SdkInitialisationId id, SdkInitialisation initialisation, TeamSpaceId owner, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
