using System.Globalization;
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
using Foundry.UnitTest.Authorization;
using Reqnroll;

// Bindings of personal-token-revocation.feature (A6.4): two replicas on the same files; each person is read from the claims of their
// identity, or from a token, with the roles in force when they ask, as a request does.
namespace Foundry.UnitTest.PersonalTokens;

[Binding]
[Scope(Tag = "personal-token-revocation")]
public sealed class TokenRevocationSteps : IDisposable
{
    private const string Administrators = "foundry-admins";
    private static readonly TeamSpaceId[] Spaces = [new("checkout"), new("paiements")];

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-token-revocation-").FullName;
    private readonly PassTime clock = new();
    private readonly FileRoleJournal roles;
    private readonly Dictionary<string, (PersonalTokenId Id, TokenFingerprint Fingerprint)> created = [];
    private readonly Replica first;
    private readonly Replica second;
    private PersonalTokensViewModel? mine;
    private IssuedTokensViewModel? issued;
    private Exception? refusal;

    public TokenRevocationSteps()
    {
        roles = new FileRoleJournal(directory);
        (first, second) = (new Replica(directory), new Replica(directory));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^(?:que )?nous sommes le (\S+) à (\S+)$")]
    [When(@"^nous sommes le (\S+) à (\S+)$")]
    public void At(string day, string time) => clock.Now = InstantOf(day, time);

    [Given(@"^(?:que )?Karim est Contributeur de checkout et de paiements$")]
    public Task KarimContributes() => Task.WhenAll(Spaces.Select(space => GiveAsync("karim", space, SpaceRole.Contributor)));

    [Given(@"^(?:que )?(Paul|Lina) est (Administrateur|Contributeur) de checkout$")]
    public Task Holds(string person, string role) => GiveAsync(person, Spaces[0], role == "Administrateur" ? SpaceRole.Administrator : SpaceRole.Contributor);

    [Given(@"^(?:que )?Nadia administre l'instance$")]
    public static void NadiaAdministers()
    {
        // Her group says so: OnTheWebPage gives it to her alone.
    }

    [Given(@"^(?:que )?Nadia retire à Karim ses rôles$")]
    public Task Withdrawn() => Task.WhenAll(Spaces.Select(space => GiveAsync("karim", space, null)));

    [Given(@"^(?:que )?Karim a créé le jeton « ([^»]+) » pour (\S+), en Lecture, pour (\d+) jours$")]
    public async Task Created(string name, string space, int days)
    {
        var token = (Id: new PersonalTokenId(Guid.NewGuid()), PersonalTokenText.Of(RandomNumberGenerator.GetBytes(PersonalTokenText.RandomBytes)).Fingerprint());
        var karim = OnTheWebPage("Karim");
        await new CreatePersonalTokenUseCase(first.Tokens, first.Policies, SignedInAs(karim), clock, await RightsOfAsync(karim))
            .HandleAsync(new CreatePersonalTokenCommand(token.Id, token.Item2, new TypedToken(name, space, "reading", days)), Token);
        created[name] = token;
    }

    [Given(@"^(?:que )?le jeton « ([^»]+) » sert le (\S+) à (\S+)$")]
    [When(@"^le jeton « ([^»]+) » sert le (\S+) à (\S+)$")]
    public Task Serves(string name, string day, string time) => ServesOn(first, name, day, time);

    [When(@"^le jeton « ([^»]+) » sert sur une autre réplique le (\S+) à (\S+)$")]
    public Task ServesElsewhere(string name, string day, string time) => ServesOn(second, name, day, time);

    [When(@"^(?:que )?Karim ouvre « Mes jetons »$")]
    public async Task OpensTheirs()
    {
        Assert.Null(refusal);
        mine = await second.ListAsync(SignedInAs(OnTheWebPage("Karim")), clock, Token);
    }

    [When(@"^(\S+) ouvre les jetons de (.+)$")]
    public Task OpensThoseOf(string person, string space) => OpenAsync(OnTheWebPage(person), space);

    // An agent carries the identity of who authorised it, for one team space.
    [When(@"^l'agent de (\S+) ouvre les jetons de (.+)$")]
    public Task AgentOpensThoseOf(string person, string space)
    {
        var agent = OnTheWebPage(person);
        ((ClaimsIdentity)agent.Identity!).AddClaim(new Claim(ClaimsUserAuthorization.ConsentClaim, "checkout"));
        return OpenAsync(agent, space);
    }

    // Her identity does not say when the page read it.
    [When(@"^(\S+), hors de la page web, ouvre les jetons de (.+)$")]
    public Task OpensOutOfThePage(string person, string space) => OpenAsync(OnTheWebPage(person), space, readAt: null);

    private Task OpenAsync(ClaimsPrincipal person, string space) => OpenAsync(person, space, clock.Now);

    private async Task OpenAsync(ClaimsPrincipal person, string space, DateTimeOffset? readAt)
    {
        PersonSignedIn signedIn = new(() => person, () => readAt, SignedInUser.MemberOf(), clock);
        var rights = await RightsOfAsync(person);
        refusal = await Record.ExceptionAsync(async () => issued = space == "l'instance"
            ? await new ListInstanceTokensUseCase(second.Sources, signedIn, clock, rights).HandleAsync(Token)
            : await new ListSpaceTokensUseCase(second.Sources, signedIn, clock, rights).HandleAsync(new ListSpaceTokensQuery(new TeamSpaceId(space)), Token));
    }

    [Given(@"^(?:que )?(\S+) révoque « ([^»]+) »$")]
    [When(@"^(\S+) révoque « ([^»]+) »$")]
    public async Task Revokes(string person, string name) => refusal = await Record.ExceptionAsync(() => RevokeAsync(first, OnTheWebPage(person), created[name].Id));

    [When(@"^Karim révoque « ([^»]+) » avec le jeton « ([^»]+) »$")]
    public async Task RevokesWithAToken(string name, string other) =>
        refusal = await Record.ExceptionAsync(async () => await RevokeAsync(first, PersonalTokenIdentity.Of(await second.CallAsync(created[other].Fingerprint, clock, Token), "preferred_username"), created[name].Id));

    [When(@"^Paul et Nadia révoquent « ([^»]+) » en même temps$")]
    public Task RevokeAtOnce(string name) => Task.WhenAll(
        Task.Run(() => RevokeAsync(first, OnTheWebPage("Paul"), created[name].Id), Token), Task.Run(() => RevokeAsync(second, OnTheWebPage("Nadia"), created[name].Id), Token));

    [Given(@"^une révocation illisible dans le journal des jetons$")]
    public async Task DamagedRevocation()
    {
        var kept = await File.ReadAllTextAsync(Journal, Token);
        await File.WriteAllTextAsync(Journal, kept.Replace("\"by\":\"karim\"", "\"by\":\"\"", StringComparison.Ordinal), Token);
    }

    [Given(@"^un dernier usage illisible de « ([^»]+) »$")]
    public Task DamagedUse(string name) =>
        File.WriteAllTextAsync(Path.Combine(directory, ".access", "personal-token-uses", created[name].Fingerprint.Value), "hier", Token);

    // The identifier of Karim at the provider is written as their name.
    [Given(@"^(?:que )?ce que Foundry a lu de Karim (ne se lit plus|n'est plus là)$")]
    public async Task LostReading(string how)
    {
        var reading = Assert.Single(Directory.GetFiles(Path.Combine(directory, ".access", "personal-token-people")));
        await File.WriteAllTextAsync(reading, "{ torn", Token);
        if (how == "n'est plus là")
        {
            File.Delete(reading);
        }
    }

    [Then(@"^il lit$")]
    public void Reads(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => (row["nom"], row["espace"], row["permission"], row["expire le"], row["dernier usage"], row["révoqué par"])),
        mine!.Tokens.Select(token => (token.Name, token.Space, token.Permission == "reading" ? "Lecture" : token.Permission, token.ExpiresOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            token.LastUseUnknown ? "inconnu" : Written(token.LastUsedAt), token.Revoked is { } by ? $"{by.Person} le {Written(by.At)}" : string.Empty)));

    [Then(@"^(?:il|elle) lit « ([^»]+) » de (\S+), puis « ([^»]+) » de (\S+)$")]
    public void ReadsBoth(string recent, string whose, string older, string whoseToo)
    {
        Assert.Null(refusal);
        Assert.Equal([(recent, whose), (older, whoseToo)], issued!.Tokens.Select(one => (one.Token.Name, one.Person)));
    }

    [Then(@"^il lit seulement « ([^»]+) », de (\S+)$")]
    public void ReadsOnly(string name, string whose)
    {
        Assert.Null(refusal);
        Assert.Equal([(name, whose)], issued!.Tokens.Select(one => (one.Token.Name, one.Person)));
    }

    [Then(@"^l'appel suivant avec « ([^»]+) » est refusé, sur chaque réplique, car le jeton est révoqué$")]
    public async Task RefusedEverywhere(string name)
    {
        Assert.Null(refusal);
        await Assert.ThrowsAsync<PersonalTokenRevokedException>(() => first.CallAsync(created[name].Fingerprint, clock, Token));
        await Assert.ThrowsAsync<PersonalTokenRevokedException>(() => second.CallAsync(created[name].Fingerprint, clock, Token));
    }

    [Then(@"^« ([^»]+) » sert encore$")]
    public async Task StillServes(string name) => Assert.Equal("karim", (await second.CallAsync(created[name].Fingerprint, clock, Token)).Person.Standing.Login);

    [Then(@"^la liste est refusée car cette personne (n'est pas membre de l'espace|ne gère pas les membres|n'administre pas l'instance)$")]
    public void ListRefused(string why) => Assert.IsType(why switch
    {
        "n'est pas membre de l'espace" => typeof(NotATeamSpaceMemberException),
        "ne gère pas les membres" => typeof(MembersManagementMissingException),
        _ => typeof(NotAnAdministratorException),
    }, refusal);

    [Then(@"^(?:il|elle) lit la même réponse que pour un jeton qui n'existe pas$")]
    public async Task SameAsUnknown()
    {
        var unknown = await Record.ExceptionAsync(() => RevokeAsync(first, OnTheWebPage("Paul"), new PersonalTokenId(Guid.NewGuid())));
        Assert.Equal((typeof(PersonalTokenNotFoundException), unknown!.Message), (refusal!.GetType(), refusal.Message));
        Assert.IsType<PersonalTokenNotFoundException>(unknown);
    }

    [Then(@"^« ([^»]+) » y est révoqué par (\S+)$")]
    public void RevokedBy(string name, string person) => Assert.Equal(person, mine!.Tokens.Single(token => token.Name == name).Revoked!.Person);

    [Then(@"^« ([^»]+) » y est révoqué par un seul des deux$")]
    public void RevokedByOne(string name) => Assert.Contains(mine!.Tokens.Single(token => token.Name == name).Revoked!.Person, (string[])["Paul", "Nadia"]);

    [Then(@"^le journal des jetons ne garde qu'une révocation$")]
    public async Task KeptOnce() => Assert.Single(await File.ReadAllLinesAsync(Journal, Token), line => line.Contains("\"revoked\"", StringComparison.Ordinal));

    [Then(@"^« ([^»]+) » y est expiré, et révoqué par personne$")]
    public void ExpiredAlone(string name) => Assert.Equal((true, null), mine!.Tokens.Where(token => token.Name == name).Select(token => (token.Expired, token.Revoked)).Single());

    [Then(@"^le dernier usage de « ([^»]+) » est (.+)$")]
    public async Task LastUse(string name, string expected)
    {
        var listed = await first.ListAsync(SignedInAs(OnTheWebPage("Karim")), clock, Token);
        Assert.Equal(expected, Written(listed.Tokens.Single(token => token.Name == name).LastUsedAt));
    }

    [Then(@"^« Mes jetons » (montre encore|ne montre plus) « ([^»]+) »$")]
    public async Task Told(string how, string name)
    {
        var listed = await first.ListAsync(SignedInAs(OnTheWebPage("Karim")), clock, Token);
        Assert.Equal(how == "montre encore", listed.Tokens.Any(token => token.Name == name));
    }

    [Then(@"^la liste est refusée car elle se lit sur la page web$")]
    [Then(@"^la révocation est refusée car elle se fait sur la page web$")]
    public void OnTheWebPageOnly() => Assert.IsType<WebSignInRequiredException>(refusal);

    [Then(@"^la révocation est refusée car Foundry ne peut pas lire les jetons$")]
    public void Unreadable() => Assert.IsType<PersonalTokensUnreadableException>(refusal);

    [Then(@"^l'appel suivant avec « ([^»]+) » est refusé car Foundry ne peut pas lire les jetons$")]
    public async Task ClosedToAll(string name) => await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => second.CallAsync(created[name].Fingerprint, clock, Token));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Journal => Path.Combine(directory, ".access", "personal-tokens.jsonl");

    private static DateTimeOffset InstantOf(string day, string time) => DateTimeOffset.Parse($"{day}T{time}:00Z", CultureInfo.InvariantCulture);

    private static string Written(DateTimeOffset? instant) => instant?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;

    private static string AddressOf(string person) => person.ToLowerInvariant() + "@acme.example";

    private static ClaimsPrincipal OnTheWebPage(string person) => new(new ClaimsIdentity(
        [
            new("iss", "https://id.acme.example"), new("sub", person.ToLowerInvariant()), new("preferred_username", person == "Karim" ? "karim" : person),
            new(ClaimsUserAuthorization.EmailClaim, AddressOf(person)), new(ClaimsUserAuthorization.EmailVerifiedClaim, "true"),
            .. person == "Nadia" ? new[] { new Claim(ClaimsUserAuthorization.GroupsClaim, Administrators) } : [],
        ], "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    private Task GiveAsync(string person, TeamSpaceId space, SpaceRole? role) => new DecideSpaceRoleUseCase(roles, clock, SignedInUser.Administrator()).HandleAsync(
        new DecideSpaceRoleCommand(new RoleDecisionId(Guid.NewGuid()), space, new RoleChoice(PersonEmail.Named(AddressOf(person))!, role), "Nadia"), Token);

    private async Task<IUserAuthorization> RightsOfAsync(ClaimsPrincipal person)
    {
        var rights = InstanceRights.Of(await roles.ReadAllAsync(Token), []);
        return new ClaimsUserAuthorization(() => person, Administrators, () => PartnerCompanies.None, () => rights);
    }

    private PersonSignedIn SignedInAs(ClaimsPrincipal person) => new(() => person, () => clock.Now, SignedInUser.MemberOf(), clock);

    private async Task RevokeAsync(Replica replica, ClaimsPrincipal person, PersonalTokenId token) =>
        await new RevokePersonalTokenUseCase(replica.Tokens, SignedInAs(person), clock, await RightsOfAsync(person)).HandleAsync(new RevokePersonalTokenCommand(token), Token);

    private async Task ServesOn(Replica replica, string name, string day, string time)
    {
        clock.Now = InstantOf(day, time);
        await replica.CallAsync(created[name].Fingerprint, clock, Token);
        await new RecordTokenUseUseCase(replica.Uses).HandleAsync(new RecordTokenUseCommand(PassId.New(), new TokenUse(created[name].Fingerprint, clock.Now)), Token);
    }

    /// <summary>What one replica holds: its own stores and what it remembers, on the files both share.</summary>
    private sealed class Replica(string directory)
    {
        public ReadablePersonalTokens Tokens { get; } = new(new FilePersonalTokens(directory), new FilePersonReadings(directory), _ => { });

        public TokenPolicyJournal Policies { get; } = new(new FileTokenPolicyLines(directory), _ => { });

        public RememberedTokenUses Uses { get; } = new(new FileTokenUses(directory), _ => { });

        public IssuedTokenSources Sources => new(Tokens, Uses, Tokens);

        public Task<TokenBearer> CallAsync(TokenFingerprint token, TimeProvider clock, CancellationToken cancellationToken) =>
            new IdentifyTokenBearerUseCase(Tokens, Tokens, Policies, clock).HandleAsync(new IdentifyTokenBearerQuery(token), cancellationToken);

        public Task<PersonalTokensViewModel> ListAsync(IPersonSignedIn person, TimeProvider clock, CancellationToken cancellationToken) =>
            new ListPersonalTokensUseCase(Sources, Policies, person, clock).HandleAsync(cancellationToken);
    }
}
