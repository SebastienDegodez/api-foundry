using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Access.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiChanges;
using Reqnroll;
using Trusted = Foundry.Domain.Access.TrustedPipelines;

// Bindings of trusted-pipelines.feature (EP-007): each caller is read from the claims of their identity, as a request does; the journal, the team spaces
// and GitHub are in memory, since their adapters have tests of their own.
namespace Foundry.UnitTest.TrustedPipelines;

[Binding]
[Scope(Tag = "trusted-pipelines")]
public sealed class TrustedPipelinesSteps
{
    private const string Day = "yyyy-MM-dd";
    private const string Administrators = "foundry-admins";
    private const string Managers = "acme-payments-managers";
    private const string OutOfThePage = ", hors de la page web";
    private const string Docs = "payments-team/acme-payments-docs";
    private const string NewName = "payments-team/docs";
    private const string Main = "refs/heads/main";
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Checkout = new("checkout-team");
    private static readonly WorkflowStart Push = new(Main, "push");

    private readonly PassTime clock = new() { Now = At("2026-12-26") };
    private readonly KeptJournal journal = new();
    private readonly Sources sources = new();
    private readonly Contracts contracts = new();
    private WorkflowRepository docs = new("101", Docs);
    private TrustedPipelinesViewModel? read;
    private string? contract;
    private Exception? refusal;

    [Given(@"^(\S+) donné par (\S+) le (\S+) comme dépôt SDK d'(\S+)$")]
    public void GivenAsSdk(string repository, string person, string day, string api) => sources.Sdks.Add(new SdkPipeline(AccessOf(repository, api), new RoleTrace(person, At(day))));

    [Given(@"^(\S+) donné comme dépôt SDK d'(\S+) sans que son auteur soit noté$")]
    public void GivenAsSdkByNobody(string repository, string api) => sources.Sdks.Add(new SdkPipeline(AccessOf(repository, api), null));

    [When(@"^(\S+) est donné comme dépôt SDK d'(\S+) (une heure après|au même instant|sans que sa date soit notée)$")]
    public void GivenAsSdkLater(string repository, string api, string when) => sources.Sdks.Add(new SdkPipeline(AccessOf(repository, api), when switch
    {
        "une heure après" => new RoleTrace("Thomas", clock.Now.AddHours(1)),
        "au même instant" => new RoleTrace("Thomas", clock.Now),
        _ => null,
    }));

    [Given(@"^(\S+) autorisé par (\S+) pour (\S+)$")]
    public Task Authorised(string repository, string person, string api) => AuthoriseAsync(CallerOf(person), repository, api);

    [Given(@"^(\S+) autorisé puis révoqué par (\S+) pour (\S+)$")]
    public async Task AuthorisedThenRevoked(string repository, string person, string api)
    {
        await AuthoriseAsync(CallerOf(person), repository, api);
        await RevokeAsync(CallerOf(person), repository, api);
    }

    [Given(@"^checkout-team/order-web autorisé pour acme-secrets$")]
    public Task AuthorisedForTheSecrets() => journal.RecordAsync(NewId(), held => held.Authorise(
        AccessOf("checkout-team/order-web", "acme-secrets"), new PipelineGrant(sources.GitHub["checkout-team/order-web"].Id, Checkout), new RoleTrace("Olga", clock.Now)), Token);

    [Given(@"^acme-secrets, privée à checkout-team$")]
    public void Secrets()
    {
        sources.Apis["acme-secrets"] = [Checkout];
        sources.Private.Add("acme-secrets");
    }

    [Given(@"^payments-team/acme-payments-docs autorisé, GitHub n'ayant pas été interrogé depuis$")]
    public async Task AuthorisedAndNothingMore()
    {
        await AuthoriseAsync(CallerOf("Inès"), Docs, "acme-payments");
        sources.Asked.Clear();
    }

    [Given(@"^payments-team/docs lié à payments-team$")]
    public void NewNameBound() => sources.Bindings[NewName] = ApiOwner.Of([Payments]);

    [Given(@"^(\S+) lié à personne$")]
    public void BoundToNobody(string repository) => sources.Bindings[repository] = ApiOwner.Common();

    [Given(@"^(?:rien n'a changé)$")]
    public static void NothingChanged()
    {
        // The other lines of the same table change something.
    }

    [Given(@"^le dépôt a été renommé payments-team/docs$")]
    public void Renamed()
    {
        RenamedAlone();
        sources.Bindings.Remove(Docs);
        sources.Bindings[NewName] = ApiOwner.Of([Payments]);
        docs = new("101", NewName);
    }

    [Given(@"^le dépôt a été renommé payments-team/docs, lié à checkout-team, sans que l'ancien nom soit délié$")]
    public void RenamedForAnotherTeam()
    {
        Renamed();
        sources.Bindings[Docs] = ApiOwner.Of([Payments]);
        sources.Bindings[NewName] = ApiOwner.Of([Checkout]);
    }

    [Given(@"^le dépôt vient d'être renommé payments-team/docs, et le jeton porte encore l'ancien nom$")]
    public void RenamedSinceTheToken()
    {
        Renamed();
        docs = new("101", Docs);
    }

    [Given(@"^payments-team/acme-payments-docs renommé payments-team/docs sur GitHub, sans que rien soit lié de nouveau$")]
    public void RenamedAlone()
    {
        Move(NewName, new ForgeRepositoryId("101", "7"));
        sources.Renamed[Docs] = NewName;
    }

    [Given(@"^le dépôt a été supprimé, puis recréé sous le même nom$")]
    public void CreatedAgain()
    {
        Move(Docs, new ForgeRepositoryId("555", "7"));
        docs = new("555", Docs);
    }

    [Given(@"^le dépôt a été transféré au compte other-org$")]
    public void Transferred()
    {
        Move("other-org/acme-payments-docs", new ForgeRepositoryId("101", "99"));
        docs = new("101", "other-org/acme-payments-docs");
    }

    [Given(@"^le pipeline est celui d'un fork$")]
    public void Forked()
    {
        sources.GitHub["other-org/acme-payments-docs"] = Known("other-org/acme-payments-docs", new ForgeRepositoryId("999", "99"));
        docs = new("999", "other-org/acme-payments-docs");
    }

    [Given(@"^un autre dépôt a pris le nom que porte le jeton$")]
    public void NameTaken() => Move(Docs, new ForgeRepositoryId("555", "7"));

    [Given(@"^la branche par défaut est devenue trunk$")]
    public void OtherDefaultBranch() => sources.GitHub[Docs] = Known(Docs, new ForgeRepositoryId("101", "7"), "trunk");

    [Given(@"^(?:que )?Foundry ne lit plus le dépôt$")]
    public void NotReadable() => sources.GitHub.Remove(Docs);

    [Given(@"^le jeton ne nomme aucun dépôt$")]
    public void Nameless() => docs = new("101", string.Empty);

    [Given(@"^(?:que )?GitHub ne répond pas$")]
    public void GitHubSilent() => sources.Meanwhile = () => throw new PipelineForgeUnavailableException();

    [Given(@"^(?:que )?Thomas ajoute (\S+) pour (\S+) pendant que Foundry interroge GitHub pour Inès$")]
    public void AuthorisedMeanwhile(string repository, string api) => sources.Meanwhile = () => AuthoriseAsync(CallerOf("Thomas"), repository, api);

    [Given(@"^acme-payments devient privée à payments-team$")]
    public void BecomesPrivate() => sources.Private.Add("acme-payments");

    [Given(@"^acme-payments passe à checkout-team$")]
    public void ChangesOwner() => sources.Apis["acme-payments"] = [Checkout];

    [Given(@"^acme-payments passe à checkout-team, à qui le dépôt est aussi lié$")]
    public void ChangesOwnerWithTheRepository()
    {
        ChangesOwner();
        sources.Bindings[Docs] = ApiOwner.Of([Payments, Checkout]);
    }

    [Given(@"^acme-payments n'a plus de propriétaire$")]
    public void LosesItsOwner() => sources.Apis["acme-payments"] = [];

    [Given(@"^le dépôt n'est plus lié à payments-team$")]
    public void Detached() => BoundToNobody(Docs);

    [Given(@"^le dépôt est lié à checkout-team au lieu de payments-team$")]
    public void BoundElsewhere() => sources.Bindings[Docs] = ApiOwner.Of([Checkout]);

    [Given(@"^acme-payments n'a pas de contrat en vigueur$")]
    public void NoContract() => contracts.Missing = true;

    [Given(@"^le journal ne se lit plus$")]
    public void Unreadable() => journal.Damaged = true;

    [When(@"^([^,]+) ajoute (\S+) pour (\S+) le (\S+)$")]
    public Task Add(string who, string repository, string api, string day)
    {
        clock.Now = At(day);
        return AuthoriseAsync(CallerOf(who), repository, api);
    }

    [When(@"^(.+) tente d'ajouter (\S+) pour (\S+)$")]
    public Task TryToAdd(string who, string repository, string api) => TryAsync(() => AuthoriseAsync(CallerOf(who), repository, api));

    [When(@"^(Inès) révoque (\S+) pour (\S+) le (\S+)$")]
    public Task Revoke(string who, string repository, string api, string day)
    {
        clock.Now = At(day);
        return RevokeAsync(CallerOf(who), repository, api);
    }

    [When(@"^Inès révoque (\S+) pour (\S+) sur un réplica dont l'horloge retarde d'un an$")]
    public Task RevokeLate(string repository, string api)
    {
        clock.Now = clock.Now.AddYears(-1);
        return RevokeAsync(CallerOf("Inès"), repository, api);
    }

    [When(@"^(Olga, qui gère acme-payments), révoque (\S+) pour (\S+)$")]
    public Task RevokeNow(string who, string repository, string api) => RevokeAsync(CallerOf(who), repository, api);

    [When(@"^(.+) tente de révoquer (\S+) pour (\S+)$")]
    public Task TryToRevoke(string who, string repository, string api) => TryAsync(() => RevokeAsync(CallerOf(who), repository, api));

    [When(@"^(Thomas) ouvre « Pipelines de confiance » dans l'Administration$")]
    public async Task Open(string who) => read = await ListAsync(CallerOf(who));

    [When(@"^(.+) tente d'ouvrir « Pipelines de confiance » dans l'Administration$")]
    public Task TryToOpen(string who) => TryAsync(async () => read = await ListAsync(CallerOf(who)));

    [When(@"^(.+) ouvre « Pipelines de confiance » sur la page d(?:e |')(\S+)$")]
    public async Task OpenOnThePage(string who, string api) => read = await ReadAsync(CallerOf(who), api);

    [When(@"^(.+) tente d'ouvrir « Pipelines de confiance » sur la page d'(\S+)$")]
    public Task TryToOpenOnThePage(string who, string api) => TryAsync(async () => read = await ReadAsync(CallerOf(who), api));

    [When(@"^le pipeline de payments-team/acme-payments-docs demande le contrat d(?:e |')(\S+)$")]
    [When(@"^son pipeline demande le contrat d'(\S+)$")]
    [When(@"^un pipeline tente de lire le contrat d'(\S+)$")]
    public Task Ask(string api) => AskAsync(Push, api);

    [When(@"^son pipeline, lancé par (\S+) sur (\S+), demande le contrat d'(\S+)$")]
    public Task AskStartedBy(string cause, string reference, string api) => AskAsync(new WorkflowStart(reference, cause), api);

    [StepDefinition(@"^le pipeline de payments-team/acme-payments-docs obtient le contrat d'(\S+)$")]
    public async Task Gets(string api)
    {
        await AskAsync(Push, api);
        GetsIt();
        Assert.Equal("contract of " + api, contract);
    }

    [Then(@"^il l'obtient$")]
    public void GetsIt()
    {
        Assert.Null(refusal);
        Assert.NotNull(contract);
    }

    [Then(@"^sa demande du contrat d'(\S+) est refusée$")]
    public async Task IsRefused(string api)
    {
        await AskAsync(Push, api);
        Refused("pipeline sans confiance pour " + api);
    }

    [Then(@"^c'est refusé : (.+)$")]
    public void Refused(string why)
    {
        Assert.Equal(why, Told());
        Assert.Equal(refusal!.GetType().Name, refusal.Message + nameof(Exception));
    }

    private string Told() => refusal switch
    {
        NotAnAdministratorException => "administrateur requis",
        NotAnInternalUserException => "réservé aux personnes de l'entreprise",
        WebSignInRequiredException => "connexion à la page requise",
        ApiManagementMissingException missing => $"gérer les API de {missing.TeamSpace}, à demander à l'administrateur",
        PipelinesReservedException reserved => $"réservé à l'équipe d'{reserved.Api.Value} et aux administrateurs",
        PipelineNotTrustedException untrusted => "pipeline sans confiance pour " + untrusted.Api.Value,
        PipelineRepositoryNotBoundException unbound => unbound.Repository.Value + " n'est pas lié à l'équipe propriétaire",
        PipelineRepositoryNotReadableException unreadable => unreadable.Repository.Value + " illisible pour Foundry",
        PipelineAlreadyAuthorisedException already => already.Repository.Value + " est déjà autorisé",
        PipelineNotAuthorisedException => "pipeline non autorisé",
        PipelineContractNotInForceException none => "aucun contrat en vigueur pour " + none.Api.Value,
        PipelineForgeUnavailableException => "GitHub injoignable",
        TrustedPipelinesUnreadableException => "journal illisible",
        _ => refusal?.ToString() ?? "accepté",
    };

    [Then(@"^il lit « (GitHub .+) »$")]
    public void Reads(string line)
    {
        var pipeline = Assert.Single(read!.Pipelines);
        Assert.Equal(line, $"{pipeline.Forge} · {pipeline.Repository} · peut lire {pipeline.Api} · ajouté par {pipeline.Person ?? "?"}{(pipeline.Sdk ? " · dépôt SDK" : "")}");
        Assert.False(pipeline.Suspended);
    }

    [Then(@"^(\S+) lit sur la page d'(\S+) « (GitHub .+) »$")]
    public async Task ReadsOnThePage(string who, string api, string line)
    {
        await OpenOnThePage(who, api);
        Reads(line);
        Assert.Equal(clock.Now, read!.Pipelines[0].At);
    }

    [Then(@"^il lit dans l'ordre « (.+) »$")]
    public void ReadsInOrder(string lines) => Assert.Equal(lines, string.Join(", ", read!.Pipelines.Select(pipeline => pipeline.Api + " " + pipeline.Repository)));

    [Then(@"^le journal affiche « (\S+) · (\S+) · (\S+) (autorisé|révoqué) pour (\S+) »$")]
    public async Task JournalShows(string person, string day, string repository, string done, string api)
    {
        var last = (await ListAsync(CallerOf("Thomas"))).Decisions[0];
        Assert.Equal((person, day, repository, done == "autorisé", api), (last.Person, last.At.ToString(Day, CultureInfo.InvariantCulture), last.Repository, last.Authorised, last.Api));
    }

    [Then(@"^le journal garde (\d+) décisions?$")]
    public void JournalKeeps(int count) => Assert.Equal(count, journal.Decisions.Count);

    [Then(@"^rien n'est enregistré$")]
    public void NothingKept() => Assert.Empty(journal.Decisions);

    [Then(@"^GitHub n'a pas été interrogé$")]
    public void GitHubNotAsked() => Assert.Empty(sources.Asked);

    [Then(@"^la liste de l'Administration montre l'autorisation (cachée|suspendue)$")]
    public async Task ShownAs(string state)
    {
        var listed = await ListAsync(CallerOf("Thomas"));
        Assert.Equal(state == "suspendue" ? [true] : [], listed.Pipelines.Select(pipeline => pipeline.Suspended));
    }

    [Then(@"^l'écran ne lui offre ni « Ajouter » ni « Révoquer »$")]
    [Then(@"^l'écran lui n'offre pas d'ajouter et de révoquer$")]
    public void NotManageable() => Assert.Equal((true, false), (read!.Readable, read.Manageable));

    [Then(@"^l'écran lui offre d'ajouter et de révoquer$")]
    public void Manageable() => Assert.Equal((true, true), (read!.Readable, read.Manageable));

    [Then(@"^l'écran ne lui montre rien$")]
    public void ShowsNothing()
    {
        Assert.Equal((false, false), (read!.Readable, read.Manageable));
        ShowsNoPipeline();
    }

    [Then(@"^l'écran ne lui montre aucun pipeline ni aucune décision$")]
    public void ShowsNoPipeline()
    {
        Assert.Empty(read!.Pipelines);
        Assert.Empty(read.Decisions);
    }

    [Then(@"^la page d'(\S+) ne montre aucun pipeline$")]
    public Task PageShowsNone(string api) => PageShowsNoneTo(api, "Inès");

    [Then(@"^la page d'(\S+) ne montre aucun pipeline à (.+)$")]
    public async Task PageShowsNoneTo(string api, string who)
    {
        var page = await ReadAsync(CallerOf(who), api);
        Assert.True(page.Readable);
        Assert.Empty(page.Pipelines);
    }

    [Then(@"^la CI du dépôt SDK (est|n'est pas) révoquée$")]
    public async Task SdkRevoked(string state)
    {
        var sdk = Assert.Single(sources.Sdks);
        Assert.Equal(state == "est", await new RevokedSdkPipelines(journal).IsRevokedAsync(sdk.Access.Api, sdk.Access.Repository, sdk.Given?.At, Token));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DateTimeOffset At(string day) => DateTimeOffset.Parse(day + "T09:00:00Z", CultureInfo.InvariantCulture);

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static PipelineAccess AccessOf(string repository, string api) => new(new ApiName(api), new RepositoryName(Forge.GitHub, repository));

    /// <summary>The documentation repository, now by this name and with these identifiers.</summary>
    private void Move(string name, ForgeRepositoryId id)
    {
        sources.GitHub.Remove(Docs);
        sources.GitHub[name] = Known(name, id);
    }

    private static ForgeRepository Known(string name, ForgeRepositoryId id, string branch = "main") => new(id, new DefaultBranch(new RepositoryName(Forge.GitHub, name), branch));

    private async Task TryAsync(Func<Task> asked) => refusal = await Record.ExceptionAsync(asked);

    private Task AskAsync(WorkflowStart start, string api)
    {
        contract = null;
        return TryAsync(async () => contract = (await new ReadPipelineContractUseCase(journal, sources, contracts)
            .HandleAsync(new ReadPipelineContractQuery(new ApiName(api), new WorkflowRun(docs, start)), Token)).Content);
    }

    private Task AuthoriseAsync(Caller caller, string repository, string api) => new AuthorisePipelineUseCase(journal, sources, caller.SignedIn, clock, caller.Rights)
        .HandleAsync(new AuthorisePipelineCommand(NewId(), AccessOf(repository, api)), Token);

    private Task RevokeAsync(Caller caller, string repository, string api) => new RevokePipelineUseCase(journal, sources, caller.SignedIn, clock, caller.Rights)
        .HandleAsync(new RevokePipelineCommand(NewId(), AccessOf(repository, api)), Token);

    private Task<TrustedPipelinesViewModel> ListAsync(Caller caller) => new ListTrustedPipelinesUseCase(journal, sources, caller.SignedIn, caller.Rights).HandleAsync(Token);

    private Task<TrustedPipelinesViewModel> ReadAsync(Caller caller, string api) =>
        new ReadApiPipelinesUseCase(journal, sources, caller.SignedIn, caller.Rights).HandleAsync(new ReadApiPipelinesQuery(new ApiName(api)), Token);

    private Caller CallerOf(string who)
    {
        var identity = who.Replace(OutOfThePage, string.Empty, StringComparison.Ordinal) switch
        {
            "Thomas" => IdentityOf("Thomas", [Administrators]),
            "Inès" => IdentityOf("Inès", ["payments-team", Managers]),
            "Karim" => IdentityOf("Karim", ["payments-team"]),
            "Olga" => IdentityOf("Olga", ["checkout-team"]),
            "Olga, qui gère acme-payments" => IdentityOf("Olga", ["checkout-team", Managers]),
            "un agent de Thomas" => IdentityOf("Thomas", [Administrators], new Claim(ClaimsUserAuthorization.ConsentClaim, "payments-team")),
            "un agent d'Inès" => IdentityOf("Inès", ["payments-team", Managers], new Claim(ClaimsUserAuthorization.ConsentClaim, "payments-team")),
            "un partenaire" => IdentityOf("Marc", ["payments-team", Managers, Administrators], new Claim(ClaimsUserAuthorization.PartnerClaim, "partner:lumen-bank")),
            "Inès, avec un jeton personnel" => PersonalTokenIdentity.Of(new TokenBearer(
                new IdentifiedPerson(new PersonId("https://id.acme.example", "Inès"), new PersonStanding("Inès", [GroupName.Named("payments-team")!, GroupName.Named(Managers)!])),
                new TokenScope(Payments, TokenAbility.Proposal)), "preferred_username"),
            "un pipeline" => new ClaimsPrincipal(new ClaimsIdentity([new("repository_id", "101"), new("ref", Main), new("event_name", "push")], "SdkPipeline")),
            _ => throw new ArgumentOutOfRangeException(nameof(who), who, "nobody of these scenarios"),
        };
        var rights = new ClaimsUserAuthorization(() => identity, Administrators, () => PartnerCompanies.None, () => ManagersOfPayments);
        DateTimeOffset? readAt = who.EndsWith(OutOfThePage, StringComparison.Ordinal) ? null : clock.Now;
        return new Caller(rights, new PersonSignedIn(() => identity, () => readAt, rights, clock));
    }

    /// <summary>The group of those who manage acme-payments, in whichever of the two team spaces they belong to.</summary>
    private static InstanceRights ManagersOfPayments { get; } = InstanceRights.Of(InstanceRoles.Undecided, [ManagedIn(Payments), ManagedIn(Checkout)]);

    private static Domain.Access.ApiRights ManagedIn(TeamSpaceId space) => Domain.Access.ApiRights.Of(space, [new ApiRightDecision(
        new ApiRightChange(new HeldApi(GroupName.Named(Managers)!, new ApiName("acme-payments")), new ApiRightReplacement(null, ApiRight.Manage)), new RoleTrace("Thomas", At("2026-12-01")))]);

    private static ClaimsPrincipal IdentityOf(string person, IEnumerable<string> groups, params Claim[] more) => new(new ClaimsIdentity(
        [new("iss", "https://id.acme.example"), new("sub", person), new("preferred_username", person), .. groups.Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group)), .. more],
        "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    private sealed record Caller(IUserAuthorization Rights, IPersonSignedIn SignedIn);

    /// <summary>The journal in memory; damaged, it answers nobody.</summary>
    private sealed class KeptJournal : IPipelineTrustJournalGateway
    {
        public List<PipelineDecision> Decisions { get; } = [];

        public bool Damaged { get; set; }

        public Task<Trusted> ReadAsync(CancellationToken cancellationToken) => Damaged
            ? throw new TrustedPipelinesUnreadableException(new InvalidDataException())
            : Task.FromResult(Trusted.Of([.. Decisions]));

        public async Task RecordAsync(RoleDecisionId id, Func<Trusted, PipelineDecision> decide, CancellationToken cancellationToken) =>
            Decisions.Add(decide(await ReadAsync(cancellationToken)));
    }

    /// <summary>The APIs and the repositories of the team spaces, the SDK repositories, and GitHub as Foundry reads it.</summary>
    private sealed class Sources : IPipelineSources
    {
        public Dictionary<string, TeamSpaceId[]> Apis { get; } = new() { ["acme-payments"] = [Payments], ["acme-ledger"] = [Payments], ["order-api"] = [Checkout] };

        public HashSet<string> Private { get; } = [];

        public Dictionary<string, ApiOwner> Bindings { get; } = new()
        {
            [Docs] = ApiOwner.Of([Payments]),
            ["payments-team/acme-payments-sdk-dotnet"] = ApiOwner.Of([Payments]),
            ["checkout-team/order-web"] = ApiOwner.Of([Checkout]),
        };

        public List<SdkPipeline> Sdks { get; } = [];

        public Dictionary<string, ForgeRepository> GitHub { get; } = new()
        {
            [Docs] = Known(Docs, new ForgeRepositoryId("101", "7")),
            ["payments-team/acme-payments-sdk-dotnet"] = Known("payments-team/acme-payments-sdk-dotnet", new ForgeRepositoryId("102", "7")),
            ["checkout-team/order-web"] = Known("checkout-team/order-web", new ForgeRepositoryId("103", "8")),
        };

        /// <summary>The names repositories had, which GitHub still leads to the one they have.</summary>
        public Dictionary<string, string> Renamed { get; } = [];

        public List<string> Asked { get; } = [];

        /// <summary>What happens once while GitHub is asked next.</summary>
        public Func<Task>? Meanwhile { get; set; }

        public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ApiName>>([.. Apis.Where(api => api.Value.Contains(space)).Select(api => new ApiName(api.Key))]);

        public Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<ApiName>>(Private.Where(api => !Apis[api].Intersect(teams).Any()).Select(api => new ApiName(api)).ToHashSet());

        public Task<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<RepositoryName, ApiOwner>>(repositories.ToDictionary(name => name, name => Bindings.GetValueOrDefault(name.Value, ApiOwner.Common())));

        public Task<IReadOnlyList<SdkPipeline>> SdksAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<SdkPipeline>>(Sdks);

        public async Task<ForgeRepository?> FindAsync(RepositoryName repository, CancellationToken cancellationToken)
        {
            Asked.Add(repository.Value);
            var meanwhile = Meanwhile;
            Meanwhile = null;
            await (meanwhile?.Invoke() ?? Task.CompletedTask);
            return GitHub.GetValueOrDefault(repository.Value) ?? GitHub.GetValueOrDefault(Renamed.GetValueOrDefault(repository.Value, string.Empty));
        }
    }

    /// <summary>The contracts of the catalogue, served to the team space that owns the API.</summary>
    private sealed class Contracts : IPipelineContracts
    {
        public bool Missing { get; set; }

        public Task<PipelineContract> InForceAsync(ApiName api, TeamSpaceId space, CancellationToken cancellationToken) => Missing
            ? throw new PipelineContractNotInForceException(api)
            : Task.FromResult(new PipelineContract(new ApiVersion("1.0.0"), space == Payments ? "contract of " + api.Value : "contract of another team"));
    }
}
