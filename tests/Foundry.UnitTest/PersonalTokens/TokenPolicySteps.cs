using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiChanges;
using Reqnroll;

// Bindings of personal-token-policy.feature (A6.2): two replicas on the same files. Each caller is read from the claims of their identity, or from
// their token, as a request does; what a token allows is asked of the same port as every use case asks. What a person reads is the message of the
// refusal, in French.
namespace Foundry.UnitTest.PersonalTokens;

[Binding]
[Scope(Tag = "personal-token-policy")]
public sealed class TokenPolicySteps : IDisposable
{
    private const string Administrators = "foundry-admins";
    private const string Issuer = "https://id.acme.example";
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private static readonly Dictionary<string, string> Permissions = new()
    {
        ["Lecture"] = "reading",
        ["Génération"] = "generation",
        ["Proposition"] = "proposal",
    };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-token-policy-").FullName;
    private readonly PassTime clock = new();
    private readonly Replica first;
    private readonly Replica second;
    private TokenFingerprint? token;
    private Exception? refusal;
    private SettingVersion? read;
    private bool signsInDaily = true;

    public TokenPolicySteps() => (first, second) = (new Replica(directory), new Replica(directory));

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^(?:que )?nous sommes le (\S+) à (\S+)$")]
    [When(@"^nous sommes le (\S+) à ([^, ]+)$")]
    public void At(string day, string time) => clock.Now = DateTimeOffset.Parse($"{day}T{time}Z", CultureInfo.InvariantCulture);

    [When(@"^nous sommes le (\S+) à (\S+), sans que Karim se reconnecte$")]
    public void AtWithoutSigningIn(string day, string time)
    {
        signsInDaily = false;
        At(day, time);
    }

    [Given(@"^(?:que )?Karim est Contributeur de checkout$")]
    public static void Contributes()
    {
        // His group names the space, which makes him a contributor of it.
    }

    [Given(@"^(?:que )?Karim a créé un jeton de (\d+) jours en (\S+)$")]
    public async Task Created(int days, string permission)
    {
        await Asks(days, permission);
        Assert.Null(refusal);
    }

    [When(@"^(?:que )?Karim demande un jeton de (\d+) jours en (\S+)$")]
    public async Task Asks(int days, string permission)
    {
        var drawn = PersonalTokenText.Of(RandomNumberGenerator.GetBytes(PersonalTokenText.RandomBytes)).Fingerprint();
        var karim = CallerOf("Karim");
        refusal = await Record.ExceptionAsync(() => new CreatePersonalTokenUseCase(first.Tokens, first.Policies, karim.SignedIn, clock, karim.Rights).HandleAsync(
            new CreatePersonalTokenCommand(new PersonalTokenId(Guid.NewGuid()), drawn, new TypedToken("poste de Karim", Checkout.Value, Permissions[permission], days)), Token));
        token ??= refusal is null ? drawn : null;
    }

    [Given(@"^(?:que )?(Nadia|Thomas) fixe la durée maximale à (\d+) jours$")]
    [When(@"^(?:que )?(Nadia|Thomas) fixe la durée maximale à (\d+) jours$")]
    public Task Shortens(string who, int days) => DecideAsync(who, new TypedTokenPolicy(null, days, null));

    [Given(@"^(?:que )?(Nadia|Thomas) retire la permission (\S+)$")]
    [When(@"^(Nadia|Thomas) retire la permission (\S+)$")]
    public Task Withdraws(string who, string permission) => DecideAsync(who, new TypedTokenPolicy(null, null, permission == "Proposition" ? "generation" : "reading"));

    [When(@"^Nadia rend la permission (\S+)$")]
    public Task GivesBack(string permission) => DecideAsync("Nadia", new TypedTokenPolicy(null, null, Permissions[permission]));

    [Given(@"^(?:que )?(Nadia|Thomas) (désactive|réactive) les jetons personnels$")]
    [When(@"^(Nadia|Thomas) (désactive|réactive) les jetons personnels$")]
    public Task Switches(string who, string how) => DecideAsync(who, new TypedTokenPolicy(how == "réactive", null, null));

    [Given(@"^(?:que )?Nadia a lu les limites$")]
    [When(@"^Nadia relit les limites$")]
    public async Task HasRead() => read = (await ReadAsync("Nadia")).Version;

    [When(@"^Nadia désactive les jetons personnels d'après ce qu'elle a lu$")]
    public async Task ClosesFromWhatWasRead() => refusal = await Record.ExceptionAsync(() => DecideAsync("Nadia", new TypedTokenPolicy(false, null, null), read));

    [When(@"^Nadia tente de fixer la durée maximale à (\d+) jours$")]
    public async Task TriesDuration(int days) => refusal = await Record.ExceptionAsync(() => DecideAsync("Nadia", new TypedTokenPolicy(null, days, null)));

    [When(@"^Nadia tente de fixer la permission « (\S+) »$")]
    public async Task TriesPermission(string permission) => refusal = await Record.ExceptionAsync(() => DecideAsync("Nadia", new TypedTokenPolicy(null, null, permission)));

    [When(@"^(.+) tente de désactiver les jetons personnels$")]
    public async Task TriesToClose(string who) => refusal = await Record.ExceptionAsync(() => DecideAsync(who, new TypedTokenPolicy(false, null, null)));

    [When(@"^(.+) tente de lire les limites$")]
    public async Task TriesToRead(string who) => refusal = await Record.ExceptionAsync(() => ReadAsync(who));

    [When(@"^les limites ne se lisent plus$")]
    public Task Damaged() => File.AppendAllTextAsync(Path.Combine(directory, ".access", "personal-token-policy.jsonl"), "{ torn }\n", Token);

    [Then(@"^(?:il|elle) lit « ([^»]+) »$")]
    public void Reads(string message) => Assert.Contains(message, Said(refusal), StringComparison.OrdinalIgnoreCase);

    [Then(@"^le jeton est créé$")]
    public async Task IsCreated()
    {
        Assert.Null(refusal);
        Assert.Single((await MineAsync()).Tokens);
    }

    [Then(@"^« Mes jetons » montre un seul jeton, qui expire le (\S+)$")]
    public async Task OnlyOne(string day) => Assert.Equal(DateOnly.Parse(day, CultureInfo.InvariantCulture), Assert.Single((await MineAsync()).Tokens).ExpiresOn);

    [Then(@"^« Mes jetons » propose « (.+) »$")]
    public async Task Offers(string permissions) => Assert.Equal(permissions, Named((await MineAsync()).Policy));

    [Then(@"^« Mes jetons » les dit (activés|désactivés)$")]
    public async Task ToldOpen(string how) => Assert.Equal(how == "activés", (await MineAsync()).Policy.Open);

    [Then(@"^ce jeton est accepté$")]
    public Task Accepted() => AcceptAsync(second);

    [Then(@"^ce jeton est refusé avec « ([^»]+) »$")]
    public async Task RefusedWith(string message) => Assert.StartsWith(message, Said(await Record.ExceptionAsync(() => AcceptAsync(second))), StringComparison.Ordinal);

    [Then(@"^ce jeton ne permet plus de proposer, et permet encore de générer$")]
    public Task MayOnlyGenerate() => OnlyGeneratesAsync(first);

    [Then(@"^ce jeton reste limité ainsi sur une autre réplique$")]
    public Task MayOnlyGenerateElsewhere() => OnlyGeneratesAsync(second);

    [Then(@"^ce jeton permet de proposer$")]
    public async Task MayPropose() => (await RightsAsync(second)).RequireTokenPermission(TokenAbility.Proposal);

    [Then(@"^ce jeton ne permet pas de générer$")]
    public async Task MayNotGenerate()
    {
        var rights = await RightsAsync(second);
        rights.RequireTokenPermission(TokenAbility.Reading);
        Assert.Throws<TokenPermissionMissingException>(() => rights.RequireTokenPermission(TokenAbility.Generation));
    }

    [Then(@"^l'instance refuse les jetons, limités à (\d+) jours et à « (.+) »$")]
    public async Task ClosedWithin(int days, string permissions)
    {
        var policy = (await ReadAsync("Nadia")).Policy;
        Assert.Equal((false, days, permissions), (policy.Open, policy.LongestDays, Named(policy)));
    }

    [Then(@"^le journal montre$")]
    public async Task JournalShows(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => string.Join(" | ", row.Values)),
        (await ReadAsync("Nadia")).Decisions.Select(decision => string.Join(" | ",
            decision.Person, decision.At.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), decision.Policy.Open ? "oui" : "non", decision.Policy.LongestDays, Named(decision.Policy))));

    [Then(@"^c'est refusé : (.+)$")]
    public void Refused(string why) => Assert.Equal(why, refusal switch
    {
        NotAnAdministratorException => "administrateur requis",
        SettingChangedException => "limites changées depuis",
        WebSignInRequiredException => "connexion à la page requise",
        _ => refusal?.ToString() ?? "accepté",
    });

    [Then(@"^rien n'est changé$")]
    public async Task NothingChanged()
    {
        var (policy, decisions, _) = await ReadAsync("Nadia");
        Assert.Empty(decisions);
        Assert.Equal((true, 90, "Lecture, Génération, Proposition"), (policy.Open, policy.LongestDays, Named(policy)));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string Named(TokenPolicyViewModel policy) => string.Join(", ", policy.Permissions.Select(code => Permissions.Single(known => known.Value == code).Key));

    private static string Said(Exception? refused) => refused is TokenDurationRefusedException { Longest: var longest }
        ? French.Text(refused.Message, TokenDuration.Shortest, longest)
        : French.Text(Assert.IsAssignableFrom<Exception>(refused).Message);

    private Task DecideAsync(string who, TypedTokenPolicy typed, SettingVersion? read = null)
    {
        var caller = CallerOf(who);
        return new DecideTokenPolicyUseCase(first.Policies, caller.SignedIn, clock, caller.Rights).HandleAsync(new DecideTokenPolicyCommand(new RoleDecisionId(Guid.NewGuid()), typed, read is null ? null : [read]), Token);
    }

    private Task<TokenPolicyJournalViewModel> ReadAsync(string who)
    {
        var caller = CallerOf(who);
        return new ReadTokenPolicyUseCase(second.Policies, caller.SignedIn, caller.Rights).HandleAsync(Token);
    }

    private Task<PersonalTokensViewModel> MineAsync() => new ListPersonalTokensUseCase(
        new IssuedTokenSources(second.Tokens, new RememberedTokenUses(new FileTokenUses(directory)), second.Tokens), second.Policies, CallerOf("Karim").SignedIn, clock).HandleAsync(Token);

    /// <summary>A call with the token first created, once Karim opened the page that day unless the scenario says otherwise.</summary>
    private async Task<TokenBearer> AcceptAsync(Replica replica)
    {
        if (signsInDaily)
        {
            var karim = CallerOf("Karim");
            await new RefreshPersonReadingUseCase(replica.Tokens, karim.SignedIn, karim.Rights).HandleAsync(new RefreshPersonReadingCommand(new PersonId(Issuer, "Karim")), Token);
        }

        return await new IdentifyTokenBearerUseCase(replica.Tokens, replica.Tokens, replica.Policies, clock).HandleAsync(new IdentifyTokenBearerQuery(token!), Token);
    }

    private async Task<ClaimsUserAuthorization> RightsAsync(Replica replica) => RightsOf(PersonalTokenIdentity.Of(await AcceptAsync(replica), "preferred_username"));

    private async Task OnlyGeneratesAsync(Replica replica)
    {
        var rights = await RightsAsync(replica);
        rights.RequireTokenPermission(TokenAbility.Generation);
        Assert.Equal("Ce jeton ne permet pas de proposer", Said(Assert.Throws<TokenPermissionMissingException>(() => rights.RequireTokenPermission(TokenAbility.Proposal))));
    }

    private Caller CallerOf(string who)
    {
        var identity = who switch
        {
            "Karim" => IdentityOf(who, Checkout.Value),
            "Nadia" or "Thomas" => IdentityOf(who, Administrators),
            "Nadia, hors de la page web" => IdentityOf("Nadia", Administrators),
            "un agent de Nadia" => IdentityOf("Nadia", Administrators, new Claim(ClaimsUserAuthorization.ConsentClaim, Checkout.Value)),
            "Nadia, avec un jeton personnel" => PersonalTokenIdentity.Of(new TokenBearer(
                new IdentifiedPerson(new PersonId(Issuer, "Nadia"), new PersonStanding("Nadia", [GroupName.Named(Administrators)!])), new TokenScope(Checkout, TokenAbility.Proposal)), "preferred_username"),
            _ => throw new ArgumentOutOfRangeException(nameof(who), who, "nobody of these scenarios"),
        };
        var rights = RightsOf(identity);
        DateTimeOffset? readAt = who.EndsWith("hors de la page web", StringComparison.Ordinal) ? null : clock.Now;
        return new Caller(rights, new PersonSignedIn(() => identity, () => readAt, rights, clock));
    }

    private static ClaimsUserAuthorization RightsOf(ClaimsPrincipal identity) => new(() => identity, Administrators, () => PartnerCompanies.None, () => InstanceRights.Undecided);

    private static ClaimsPrincipal IdentityOf(string person, string group, params Claim[] more) => new(new ClaimsIdentity(
        [new("iss", Issuer), new("sub", person), new("preferred_username", person), new(ClaimsUserAuthorization.GroupsClaim, group), .. more],
        "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    private sealed record Caller(IUserAuthorization Rights, IPersonSignedIn SignedIn);

    /// <summary>What one replica holds: its own stores, on the files both share.</summary>
    private sealed class Replica(string directory)
    {
        public ReadablePersonalTokens Tokens { get; } = new(new FilePersonalTokens(directory), new FilePersonReadings(directory), _ => { });

        public TokenPolicyJournal Policies { get; } = new(new FileTokenPolicyLines(directory), _ => { });
    }
}
