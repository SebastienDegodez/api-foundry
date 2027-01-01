using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiAssignments;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;
using Foundry.UnitTest.TeamFolderEditing;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

// Bindings of personal-tokens.feature (A6.1, A6.3): the tokens, the last readings and the roles are kept in the real files; Karim is read
// from the claims of his identity, or from his token, with the rights in force when he asks, as a request does. Each call goes through
// the check the entry point makes before any route, then through the use case itself.
namespace Foundry.UnitTest.PersonalTokens;

[Binding]
[Scope(Tag = "personal-tokens")]
public sealed class PersonalTokensSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string Address = "karim@acme.example";
    private const string CartApi = "cart-api";

    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly TeamSpaceId Paiements = new("paiements");
    private static readonly ProposalId Examples = new("cart-api-1.0");
    private static readonly RepositoryName Repository = new(Forge.GitHub, "acme/checkout");
    private static readonly ReviewItemKey Example = new(new OperationKey("GET /carts"), new ItemName("One cart"));

    private static readonly Dictionary<string, string> Permissions = new()
    {
        ["Lecture"] = "reading",
        ["Génération"] = "generation",
        ["Proposition"] = "proposal",
    };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-personal-tokens-").FullName;
    private readonly PassTime clock = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly CountedForge forge = new();
    private readonly PublishedEvents events = new();
    private readonly Assigned assigned = new();
    private PullRequestOrigin? asked;
    private readonly CartContract contract = new(RepositoryBranch.Of(Forge.GitHub, Repository.Value, "main"));
    private readonly FileRoleJournal roles;
    private readonly ReadablePersonalTokens tokens;
    private readonly TokenPolicyJournal policies;
    private Dictionary<string, TeamSpaceId> owners = [];
    private List<string> groups = [];
    private DateTimeOffset? readAt;
    private string? token;
    private CatalogueViewModel? catalogue;
    private object? produced;
    private string[] kept = [];
    private Exception? refusal;

    public PersonalTokensSteps()
    {
        roles = new FileRoleJournal(directory);
        tokens = new ReadablePersonalTokens(new FilePersonalTokens(directory), new FilePersonReadings(directory), _ => { });
        policies = new TokenPolicyJournal(new FileTokenPolicyLines(directory), _ => { });
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^(?:que )?nous sommes le (\S+)$")]
    public void Today(string day) => clock.Now = InstantOf(day, "09:00:00");

    [Given(@"^(\S+) et (\S+), API de checkout, et (\S+), API de paiements$")]
    public void TheApis(string first, string second, string other) => owners = new() { [first] = Checkout, [second] = Checkout, [other] = Paiements };

    [Given(@"^(?:que )?Karim est Contributeur de checkout, rôle donné à son nom$")]
    public Task Contributor() => GiveAsync(SpaceRole.Contributor);

    [Given(@"^(?:que )?Nadia fait de Karim un Lecteur de checkout$")]
    public Task Reader() => GiveAsync(SpaceRole.Reader);

    [When(@"^Nadia retire à Karim son rôle dans checkout$")]
    public Task Withdraw() => GiveAsync(null);

    [Given(@"^(?:que )?Karim est membre de paiements par son groupe$")]
    public void Group() => groups = [Paiements.Value];

    [Given(@"^(?:que )?Karim a créé le jeton « ([^»]+) » pour (\S+), en (\S+), pour (\d+) jours$")]
    [When(@"^Karim crée le jeton « ([^»]+) » pour (\S+), en (\S+), pour (\d+) jours$")]
    public async Task Create(string name, string space, string permission, int days)
    {
        await TryToCreate(name, space, permission, days);
        Assert.Null(refusal);
    }

    [When(@"^Karim tente de créer le jeton « ([^»]+) » pour (\S+), en (\S+), pour (\d+) jours$")]
    public async Task TryToCreate(string name, string space, string permission, int days) =>
        await CreateAsync(OnTheWebPage(), new TypedToken(name, space, Permissions[permission], days));

    [When(@"^Karim tente de créer un jeton sans dire l'espace$")]
    public async Task TryToCreateNowhere() => await CreateAsync(OnTheWebPage(), new TypedToken("ailleurs", null, "reading", 30));

    [When(@"^Karim crée un autre jeton avec ce jeton$")]
    public async Task CreateWithTheToken() =>
        await CreateAsync(await IdentityOfTheTokenAsync(), new TypedToken("un autre", Checkout.Value, "reading", 30));

    [Then(@"^Karim voit le jeton, qui commence par « (\S+) »$")]
    public void Shown(string prefix) => Assert.StartsWith(prefix, token, StringComparison.Ordinal);

    [Then(@"^« Mes jetons » montre$")]
    public async Task Listed(DataTable expected)
    {
        var shown = await ListAsync();
        Assert.Equal(
            expected.Rows.Select(row => (row["nom"], row["espace"], Permissions[row["permission"]], row["expire le"], row["expiré"] == "oui")),
            shown.Tokens.Select(one => (one.Name, one.Space, one.Permission, one.ExpiresOn.ToString(Day, CultureInfo.InvariantCulture), one.Expired)));
    }

    [Then(@"^ni « Mes jetons » ni ce que Foundry garde ne contiennent le jeton$")]
    public async Task NeverTheToken()
    {
        var random = token![PersonalTokenText.Prefix.Length..];
        Assert.DoesNotContain(random, string.Concat((await ListAsync()).Tokens), StringComparison.Ordinal);
        var kept = Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
        Assert.NotEmpty(kept);
        Assert.All(kept, file => Assert.DoesNotContain(random, File.ReadAllText(file), StringComparison.Ordinal));
    }

    [Given(@"^(?:que )?Karim liste les API de son équipe avec ce jeton$")]
    [When(@"^(?:que )?Karim liste les API de son équipe avec ce jeton$")]
    public Task ListApis() => CallAsync(async user =>
        catalogue = await new ReadCatalogueUseCase(new KeptApis(owners), new NoKeptOperations(), new StalenessThreshold(TimeSpan.FromDays(90)), clock, user)
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.Mine, null), Token));

    [When(@"^Karim liste les API de son équipe avec ce jeton le (\S+) à (\S+)$")]
    public Task ListApisAt(string day, string time)
    {
        clock.Now = InstantOf(day, time);
        return ListApis();
    }

    [Then(@"^il lit (\S+) et (\S+)$")]
    public void Reads(string first, string second)
    {
        Assert.Null(refusal);
        Assert.Equal([first, second], catalogue!.Apis.Select(api => api.Api.Name.Value));
    }

    [Then(@"^il ne lit pas (\S+)$")]
    public void DoesNotRead(string api) => Assert.DoesNotContain(api, catalogue!.Apis.Select(one => one.Api.Name.Value));

    [Given(@"^une proposition d'exemples de checkout, relue par Karim$")]
    public async Task ReviewedProposal()
    {
        await new SubmitProposalUseCase(proposals, Authorization.Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Examples, Checkout, CartApi, "1.0", Examples.Value,
            [new SubmittedFile("examples/cart-api-1.0.examples.yaml", "kind: APIExamples\n")], [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]), Token);
        await new AcceptItemUseCase(proposals.ToChange(), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock())
            .HandleAsync(new AcceptItemCommand(Examples, Checkout, Example, new Reviewer("Karim")), Token);
    }

    [Given(@"^cart-api, affectée à paiements$")]
    public void AssignedElsewhere() => assigned.Give(CartApi, Paiements.Value);

    [Then(@"^la demande est refusée car cart-api appartient à paiements$")]
    public void OwnedElsewhere() => Assert.Equal([Paiements], Assert.IsType<ApiOwnedByAnotherTeamException>(refusal).Owner.Teams);

    [When(@"^Karim ouvre une PR d'exemples avec ce jeton$")]
    public Task OpenPullRequest() => CallAsync(user => new OpenPullRequestUseCase(new ProposalAccess(proposals, user, new Unowned()), proposals,
            new OpenPullRequestSources(AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(assigned)),
                DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks())), forge, TraceDoubles.Untraced())
        .HandleAsync(new OpenPullRequestCommand(Examples, Checkout, RepositoryBranch.Of(Forge.GitHub, Repository.Value, "main"), new Reviewer("Karim")), Token));

    [When(@"^Karim ouvre une PR qui corrige le contrat de cart-api avec ce jeton$")]
    public Task CorrectContract() => OpenAsync(PullRequestKind.ContractCorrection, user => new OpenContractCorrectionPullRequestUseCase(contract, ContractSources(user), contract, forge, ContractJournal())
        .HandleAsync(new OpenContractCorrectionPullRequestCommand(Checkout, new ContractCorrectionId(CartContract.Key, contract.Previewed), new Reviewer("Karim")), Token));

    [When(@"^Karim ouvre une PR qui aligne le contrat de cart-api sur son trafic avec ce jeton$")]
    public Task UpdateContract() => OpenAsync(PullRequestKind.ContractUpdate, user => new OpenContractUpdatePullRequestUseCase(contract, ContractSources(user), contract, forge, ContractJournal())
        .HandleAsync(new OpenContractUpdatePullRequestCommand(Checkout, new ContractUpdateId(CartContract.Api, contract.Previewed), new Reviewer("Karim")), Token));

    [When(@"^Karim ouvre une PR qui change un dictionnaire de checkout avec ce jeton$")]
    public Task ChangeTeamFolder() => CallAsync(user => new OpenTeamFolderPullRequestUseCase(
            TeamFolderReadsOf(user), TeamFolderReads.Of(new InMemoryTeamFolderTexts()), contract, forge, events)
        .HandleAsync(new OpenTeamFolderPullRequestCommand(Checkout, DictionaryChange, new Reviewer("Karim")), Token));

    [When(@"^Karim essaie une PR qui change un dictionnaire de checkout avec ce jeton$")]
    public Task TryTeamFolder() => CallAsync(user => new TryTeamFolderPullRequestUseCase(
            TeamFolderReadsOf(user), TeamFolderReads.Of(new InMemoryTeamFolderTexts()), contract)
        .HandleAsync(new TryTeamFolderPullRequestQuery(Checkout, DictionaryChange, new Reviewer("Karim")), Token).AsTask());

    private Task OpenAsync(PullRequestKind kind, Func<IUserAuthorization, Task> open)
    {
        asked = new PullRequestOrigin(kind, null);
        return CallAsync(open);
    }

    private static TeamFolderChangeId DictionaryChange =>
        new(new DictionaryEdit("pastry-names.csv", "name\nOpera\n"), RepositoryBranch.Of(Forge.GitHub, Repository.Value, "main"));

    private OpenTeamFolderSources TeamFolderReadsOf(IUserAuthorization user) =>
        new(AdminBindings.DeclaredAndBound(new Declared()), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(assigned)), contract, user);

    [When(@"^Karim accepte avec ce jeton un exemple d'une proposition de paiements qui n'existe pas$")]
    public Task AcceptElsewhere() => CallAsync(user => new AcceptItemUseCase(new ProposalAccess(proposals, user, new Unowned()), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock())
        .HandleAsync(new AcceptItemCommand(new ProposalId("payments-api-1.0"), Paiements, Example, new Reviewer("Karim")), Token));

    [Then(@"^Foundry annonce la PR$")]
    public void Announced() => Assert.Equal(
        (Checkout, asked, RepositoryBranch.Of(Forge.GitHub, Repository.Value, "main"), forge.Branch!, "https://github.com/acme/checkout/pull/7"),
        Assert.IsType<PullRequestOpened>(Assert.Single(events.Published)) is var announced
            ? (announced.TeamSpaceId, announced.Origin, announced.Base, announced.Opened.Branch.Value, announced.Opened.Address.OriginalString)
            : default);

    [Then(@"^aucune PR n'est ouverte$")]
    public void NoPullRequest() => Assert.Equal(0, forge.Opened);

    [Then(@"^la PR est ouverte$")]
    public void PullRequestOpened()
    {
        Assert.Null(refusal);
        Assert.Equal(1, forge.Opened);
    }

    [When(@"^Karim génère les exemples de cart-api avec ce jeton$")]
    public Task Generate() => CallAsync(async user =>
    {
        InMemoryContractReader contracts = new();
        var contract = ContractMother.Document(CartApi + " 1.0");
        contracts.Prepare(contract.Name, ContractMother.RestContract(CartApi + " 1.0", [ContractMother.Operation("lire une commande")]));
        InMemoryTeamFolder folder = new();
        folder.Configure(Checkout, "4211");
        produced = await ContractExampleProposals.Of(new TeamGenerationSettings(new TeamSpaceSettings(folder, new NoTeamAiChoices())), contracts,
                new FixedApiExamplesWriter(), AlgorithmCatalog.Of([]), new SeededDrawSource(), user)
            .HandleAsync(new GenerateExamplesQuery("p-1", Checkout, contract), Token);
    });

    [Then(@"^les exemples sont produits$")]
    public void ExamplesProduced()
    {
        Assert.Null(refusal);
        Assert.NotNull(produced);
    }

    [When(@"^Karim, sorti du groupe paiements, se reconnecte à la page web le (\S+)$")]
    public async Task SignInAgain(string day)
    {
        clock.Now = InstantOf(day, "09:00:00");
        groups = [];
        await OpenThePageAsync();
    }

    [Given(@"^(?:que )?Karim, sorti du groupe paiements, ouvre la page web sur une session du (\S+)$")]
    [When(@"^(?:que )?Karim ouvre encore la page web sur sa session du (\S+)$")]
    public Task OpenThePage(string day) => OnTheSessionOf(day, [], OpenThePageAsync);

    [When(@"^Karim, sur une session du (\S+) où il était de paiements, crée un jeton pour paiements$")]
    public Task CreateOnTheOlderSession(string day) => OnTheSessionOf(day, [Paiements.Value], () => Create("paie", Paiements.Value, "Lecture", 30));

    [Given(@"^une ligne illisible dans le journal des jetons$")]
    public async Task DamagedJournal()
    {
        await File.AppendAllTextAsync(Path.Combine(directory, ".access", "personal-tokens.jsonl"), "{ torn }\n", Token);
        kept = Kept();
    }

    [Then(@"^la demande est refusée car Foundry ne peut pas lire les jetons$")]
    public void Unreadable() => Assert.IsType<PersonalTokensUnreadableException>(refusal);

    [Then(@"^Foundry n'a rien écrit$")]
    public void NothingWritten() => Assert.Equal(kept, Kept());

    [Then(@"^« Mes jetons » date ses groupes du (\S+)$")]
    public async Task GroupsReadOn(string day) => Assert.Equal(day, (await ListAsync()).GroupsReadAt!.Value.ToString(Day, CultureInfo.InvariantCulture));

    [Then(@"^la demande est refusée car le jeton ne permet pas de proposer$")]
    public void MayNotPropose() => Assert.Equal("TokenMayNotPropose", Assert.IsType<TokenPermissionMissingException>(refusal).Message);

    [Then(@"^la demande est refusée car Karim ne fait que lire checkout$")]
    public void OnlyReads() => Assert.IsType<ReaderMayNotChangeException>(refusal);

    [Then(@"^la demande est refusée car Karim doit se connecter à la page web$")]
    public void WebSignIn() => Assert.IsType<WebSignInRequiredException>(refusal);

    [Then(@"^la demande est refusée car (\S+) n'est pas ouvert à Karim$")]
    public void NotAMember(string space) => Assert.Equal(space, Assert.IsType<NotATeamSpaceMemberException>(refusal).TeamSpace);

    [Then(@"^la demande est refusée car aucun espace n'est nommé$")]
    public void NoSpace() => Assert.Empty(Assert.IsType<NotATeamSpaceMemberException>(refusal).TeamSpace);

    [Then(@"^le jeton est refusé$")]
    public void Refused() => Assert.IsType<PersonalTokenRefusedException>(refusal);

    [Then(@"^le jeton est refusé car il a expiré$")]
    public void Expired() => Assert.IsType<PersonalTokenExpiredException>(refusal);

    /// <summary>What Karim does on a session whose identity was read that day: the day it is does not change.</summary>
    private async Task OnTheSessionOf(string day, List<string> read, Func<Task> does)
    {
        (groups, readAt) = (read, InstantOf(day, "09:00:00"));
        await does();
        readAt = null;
    }

    private async Task OpenThePageAsync()
    {
        var person = OnTheWebPage();
        var signedIn = SignedInAs(person);
        await new RefreshPersonReadingUseCase(tokens, signedIn, await RightsOfAsync(person)).HandleAsync(new RefreshPersonReadingCommand(signedIn.Read()!.Person.Id), Token);
    }

    private string[] Kept() => [.. Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(File.ReadAllText)];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DateTimeOffset InstantOf(string day, string time) => DateTimeOffset.Parse(day + "T" + time + "Z", CultureInfo.InvariantCulture);

    private Task GiveAsync(SpaceRole? role) => new DecideSpaceRoleUseCase(roles, clock, SignedInUser.Administrator()).HandleAsync(
        new DecideSpaceRoleCommand(new RoleDecisionId(Guid.NewGuid()), Checkout, new RoleChoice(PersonEmail.Named(Address)!, role), "Nadia"), Token);

    private ClaimsPrincipal OnTheWebPage() => new(new ClaimsIdentity(
        [
            new("iss", "https://id.acme.example"), new("sub", "7f3c"), new("preferred_username", "karim"), new(ClaimsUserAuthorization.EmailClaim, Address), new(ClaimsUserAuthorization.EmailVerifiedClaim, "true"),
            .. groups.Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group)),
        ], "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    /// <summary>Who the token makes the caller: read again from what Foundry keeps, at each call.</summary>
    private async Task<ClaimsPrincipal> IdentityOfTheTokenAsync() => PersonalTokenIdentity.Of(
        await new IdentifyTokenBearerUseCase(tokens, tokens, policies, clock).HandleAsync(new IdentifyTokenBearerQuery(PersonalTokenText.Read(token)!.Fingerprint()), Token), "preferred_username");

    private async Task<IUserAuthorization> RightsOfAsync(ClaimsPrincipal person)
    {
        var rights = InstanceRights.Of(await roles.ReadAllAsync(Token), []);
        return new ClaimsUserAuthorization(() => person, "foundry-admins", () => PartnerCompanies.None, () => rights);
    }

    private PersonSignedIn SignedInAs(ClaimsPrincipal person) => new(() => person, () => readAt ?? clock.Now, SignedInUser.MemberOf(), clock);

    private Task<PersonalTokensViewModel> ListAsync() =>
        new ListPersonalTokensUseCase(new IssuedTokenSources(tokens, new RememberedTokenUses(new FileTokenUses(directory)), tokens), policies, SignedInAs(OnTheWebPage()), clock).HandleAsync(Token);

    private async Task CreateAsync(ClaimsPrincipal person, TypedToken typed)
    {
        var drawn = PersonalTokenText.Of(RandomNumberGenerator.GetBytes(PersonalTokenText.RandomBytes));
        var create = new CreatePersonalTokenUseCase(tokens, policies, SignedInAs(person), clock, await RightsOfAsync(person));
        refusal = await Record.ExceptionAsync(() => create.HandleAsync(new CreatePersonalTokenCommand(new PersonalTokenId(Guid.NewGuid()), drawn.Fingerprint(), typed), Token));
        token = refusal is null ? drawn.Reveal() : token;
    }

    private ContractChangeSources ContractSources(IUserAuthorization user) =>
        new(contract, AdminBindings.DeclaredAndBound(new Declared()), contract, new ScriptedDeliveryChecks(), user);

    private ContractChangeJournal ContractJournal() =>
        new(new InMemoryContractChangeJournal(), new FixedDecisionClock(), TraceDoubles.SilentContractChangeLog(), events);

    private async Task CallAsync(Func<IUserAuthorization, Task> request) => refusal = await Record.ExceptionAsync(async () =>
    {
        var user = await RightsOfAsync(await IdentityOfTheTokenAsync());
        user.RequireTokenPermission(TokenAbility.Reading);
        await request(user);
    });

    /// <summary>The catalogue the last pass kept: each API with the team that owns it.</summary>
    private sealed class KeptApis(IReadOnlyDictionary<string, TeamSpaceId> owners) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(InternalCatalogue.Of(
            owners.Select(owned => new CatalogueEntry(new ServedApi(ApiIdentity.Of(owned.Key, "1.0"), ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of([owned.Value]), new ImportDate(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero))))),
            new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero)));
    }

    private sealed class CountedForge : IPullRequestForgeGateway
    {
        public int Opened { get; private set; }

        public string? Branch { get; private set; }

        public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken) => ValueTask.FromResult<Uri?>(null);

        public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            Opened++;
            Branch = delivery.Branch().Value;
            return ValueTask.FromResult(new OpenedPullRequest(new Uri("https://github.com/acme/checkout/pull/7"), delivery.Branch(), new PullRequestPin("7", new MergeCommit("abc123"))));
        }
    }

    private sealed class Declared : IInMemoryRepositories
    {
        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Repositories(teamSpaceId));

        public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => new([Repository]);
    }
}
