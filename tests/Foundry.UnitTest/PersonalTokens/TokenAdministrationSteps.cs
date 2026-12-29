using System.Security.Claims;
using System.Security.Cryptography;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiChanges;
using Reqnroll;

// Bindings of personal-token-administration.feature (A6.1): the tokens, their policy and the roles are kept in the real files. A person is
// read from the claims of their identity, the script from the token it holds, with the roles in force when each of them asks, as a request does.
namespace Foundry.UnitTest.PersonalTokens;

[Binding]
[Scope(Tag = "personal-token-administration")]
public sealed class TokenAdministrationSteps : IDisposable
{
    private const string Administrators = "foundry-admins";
    private const string Payments = "payments-team";

    private static readonly Dictionary<string, string> Permissions = new()
    {
        ["Lecture"] = "reading",
        ["Génération"] = "generation",
        ["Proposition"] = "proposal",
        ["Administration"] = "administration",
    };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-token-administration-").FullName;
    private readonly PassTime clock = new();
    private readonly FileRoleJournal roles;
    private readonly ReadablePersonalTokens tokens;
    private readonly TokenPolicyJournal policies;
    private readonly IssuedTokenSources sources;
    private (PersonalTokenId Id, TokenFingerprint Fingerprint) created;
    private PersonalTokensViewModel? mine;
    private Exception? refusal;

    public TokenAdministrationSteps()
    {
        roles = new FileRoleJournal(directory);
        tokens = new ReadablePersonalTokens(new FilePersonalTokens(directory), new FilePersonReadings(directory), _ => { });
        policies = new TokenPolicyJournal(new FileTokenPolicyLines(directory), _ => { });
        sources = new IssuedTokenSources(tokens, new RememberedTokenUses(new FileTokenUses(directory)), tokens);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^(?:qu')?Inès administre payments-team et checkout$")]
    public async Task InesAdministers()
    {
        await GiveAsync("Inès", Payments, SpaceRole.Administrator);
        await GiveAsync("Inès", "checkout", SpaceRole.Administrator);
    }

    [Given(@"^(?:que )?Karim est Contributeur de payments-team$")]
    public Task KarimContributes() => GiveAsync("Karim", Payments, SpaceRole.Contributor);

    [Given(@"^(?:que )?Nadia administre aussi payments-team$")]
    public Task NadiaAdministersToo() => GiveAsync("Nadia", Payments, SpaceRole.Administrator);

    [When(@"^Nadia fait d'Inès un membre (Contributeur|Lecteur) de payments-team$")]
    public Task InesAdministersNoMore(string role) => GiveAsync("Inès", Payments, role == "Lecteur" ? SpaceRole.Reader : SpaceRole.Contributor);

    [Given(@"^(?:que )?Nadia autorise (Administration)$")]
    [When(@"^Nadia limite les jetons à (\S+)$")]
    public Task Allows(string permission) => DecideAsync(new TypedTokenPolicy(null, null, Permissions[permission]));

    [Given(@"^(?:que )?Nadia fixe la durée maximale à (\d+) jours$")]
    public Task Shortens(int days) => DecideAsync(new TypedTokenPolicy(null, days, null));

    [When(@"^Inès ouvre « Mes jetons »$")]
    public async Task OpensTheirs() => mine = await ListAsync(await CallerOfAsync(OnTheWebPage("Inès")));

    [Then(@"^les permissions proposées sont « (.+) »$")]
    public void Offered(string permissions) => Assert.Equal(permissions.Split(", ").Select(name => Permissions[name]), mine!.Policy.Permissions);

    [Given(@"^(?:que |qu')?(Inès|Nadia) a créé un jeton (\S+) de (\d+) jours pour (\S+)$")]
    public async Task HasCreated(string person, string permission, int days, string space)
    {
        await Asks(person, permission, days, space);
        Assert.Null(refusal);
    }

    [When(@"^(\S+) demande un jeton (\S+) de (\d+) jours pour (\S+)$")]
    public async Task Asks(string person, string permission, int days, string space)
    {
        var asked = (new PersonalTokenId(Guid.NewGuid()), Drawn());
        var caller = await CallerOfAsync(OnTheWebPage(person));
        refusal = await Record.ExceptionAsync(() => CreateAsync(caller, asked, new TypedToken("script", space, Permissions[permission], days)));
        created = refusal is null ? asked : created;
    }

    [Then(@"^le jeton est créé$")]
    public async Task IsCreated()
    {
        Assert.Null(refusal);
        Assert.Single((await ListAsync(await CallerOfAsync(OnTheWebPage("Inès")))).Tokens);
    }

    [When(@"^(?:que )?son script donne à Karim le rôle Lecteur dans (\S+)$")]
    public Task ScriptGivesARole(string space) => CallAsync(script => new DecideSpaceRoleUseCase(roles, clock, script.Rights).HandleAsync(
        new DecideSpaceRoleCommand(new RoleDecisionId(Guid.NewGuid()), new TeamSpaceId(space), new RoleChoice(AddressOf("Karim"), SpaceRole.Reader), "Inès"), Token));

    [When(@"^son script crée un espace$")]
    public Task ScriptCreatesASpace() => CallAsync(script =>
    {
        script.Rights.RequireAdministrator();
        return Task.CompletedTask;
    });

    [When(@"^son script crée un jeton$")]
    public Task ScriptCreates() => CallAsync(script => CreateAsync(script, (new PersonalTokenId(Guid.NewGuid()), Drawn()), new TypedToken("un autre", Payments, "reading", 7)));

    [When(@"^son script liste les jetons d'Inès$")]
    public Task ScriptListsTheirs() => CallAsync(ListAsync);

    [When(@"^son script liste les jetons de payments-team$")]
    public Task ScriptListsThoseOfTheSpace() => CallAsync(script =>
        new ListSpaceTokensUseCase(sources, script.SignedIn, clock, script.Rights).HandleAsync(new ListSpaceTokensQuery(new TeamSpaceId(Payments)), Token));

    [When(@"^son script révoque ce jeton$")]
    public Task ScriptRevokes() => CallAsync(script =>
        new RevokePersonalTokenUseCase(tokens, script.SignedIn, clock, script.Rights).HandleAsync(new RevokePersonalTokenCommand(created.Id), Token));

    [Then(@"^Karim est (Lecteur|Contributeur) de payments-team$")]
    public async Task KarimIs(string role)
    {
        var rights = await RightsOfAsync(OnTheWebPage("Karim"));
        Assert.Equal([new TeamSpaceId(Payments)], rights.TeamSpaces());
        Assert.Equal(role == "Contributeur", rights.ChangeableTeamSpaces().Count == 1);
    }

    [Then(@"^c'est refusé : (.+)$")]
    public void Refused(string why) => Assert.Equal(why, refusal switch
    {
        TokenPermissionNotAllowedException => "l'instance n'autorise pas cette permission",
        NotATeamSpaceMemberException { TeamSpace: "checkout" } => "cet espace n'est pas ouvert au jeton",
        NotATeamSpaceMemberException { TeamSpace: Payments } => "cet espace n'est pas ouvert à la personne",
        NotAnAdministratorException => "administrateur de l'instance requis",
        MembersManagementMissingException missing => $"Inès n'administre pas {missing.TeamSpace}",
        SpaceAdministrationMissingException missing => $"il faut administrer {missing.TeamSpace}",
        WebSignInRequiredException => "connexion à la page web requise",
        TokenDurationRefusedException refused => $"{refused.Longest} jours au plus",
        _ => refusal?.ToString() ?? "accepté",
    });

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static TokenFingerprint Drawn() => PersonalTokenText.Of(RandomNumberGenerator.GetBytes(PersonalTokenText.RandomBytes)).Fingerprint();

    private static PersonEmail AddressOf(string person) => PersonEmail.Named((person == "Inès" ? "ines" : person.ToLowerInvariant()) + "@acme.example")!;

    private static ClaimsPrincipal OnTheWebPage(string person) => new(new ClaimsIdentity(
        [
            new("iss", "https://id.acme.example"), new("sub", person), new("preferred_username", person),
            new(ClaimsUserAuthorization.EmailClaim, AddressOf(person).Value), new(ClaimsUserAuthorization.EmailVerifiedClaim, "true"),
            .. person == "Nadia" ? [new Claim(ClaimsUserAuthorization.GroupsClaim, Administrators)] : Array.Empty<Claim>(),
        ], "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    private Task GiveAsync(string person, string space, SpaceRole role) => new DecideSpaceRoleUseCase(roles, clock, Authorization.SignedInUser.Administrator()).HandleAsync(
        new DecideSpaceRoleCommand(new RoleDecisionId(Guid.NewGuid()), new TeamSpaceId(space), new RoleChoice(AddressOf(person), role), "Nadia"), Token);

    private async Task DecideAsync(TypedTokenPolicy typed)
    {
        var nadia = await CallerOfAsync(OnTheWebPage("Nadia"));
        await new DecideTokenPolicyUseCase(policies, nadia.SignedIn, clock, nadia.Rights).HandleAsync(new DecideTokenPolicyCommand(new RoleDecisionId(Guid.NewGuid()), typed, null), Token);
    }

    private Task CreateAsync(Caller caller, (PersonalTokenId Id, TokenFingerprint Fingerprint) token, TypedToken typed) =>
        new CreatePersonalTokenUseCase(tokens, policies, caller.SignedIn, clock, caller.Rights).HandleAsync(new CreatePersonalTokenCommand(token.Id, token.Fingerprint, typed), Token);

    private Task<PersonalTokensViewModel> ListAsync(Caller caller) => new ListPersonalTokensUseCase(sources, policies, caller.SignedIn, clock).HandleAsync(Token);

    /// <summary>A call of the script: its token is recognised again, then what it asks is refused or done.</summary>
    private async Task CallAsync(Func<Caller, Task> request) => refusal = await Record.ExceptionAsync(async () =>
    {
        var bearer = await new IdentifyTokenBearerUseCase(tokens, tokens, policies, clock).HandleAsync(new IdentifyTokenBearerQuery(created.Fingerprint), Token);
        await request(await CallerOfAsync(PersonalTokenIdentity.Of(bearer, "preferred_username")));
    });

    private async Task<ClaimsUserAuthorization> RightsOfAsync(ClaimsPrincipal person)
    {
        var rights = InstanceRights.Of(await roles.ReadAllAsync(Token), []);
        return new ClaimsUserAuthorization(() => person, Administrators, () => PartnerCompanies.None, () => rights);
    }

    private async Task<Caller> CallerOfAsync(ClaimsPrincipal person)
    {
        var rights = await RightsOfAsync(person);
        return new Caller(rights, new PersonSignedIn(() => person, () => clock.Now, rights, clock));
    }

    private sealed record Caller(IUserAuthorization Rights, IPersonSignedIn SignedIn);
}
