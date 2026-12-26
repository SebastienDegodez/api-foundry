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
using Foundry.UnitTest.Authorization;
using Reqnroll;

// Bindings of personal-token-limits.feature (A6.1, A6.2, NFR-A04): two replicas on the same files, each counting its own calls. A call is
// counted, recognised, then given back when it is refused, with the use cases the entry point calls; that the entry point calls them in this order, whatever the
// calls at once or left halfway, is proved by PersonalTokenLimitsApiTest. What a person reads is the message of the refusal, in French.
namespace Foundry.UnitTest.PersonalTokens;

[Binding]
[Scope(Tag = "personal-token-limits")]
public sealed class TokenLimitsSteps : IDisposable
{
    private const string Karim = "karim";
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-token-limits-").FullName;
    private readonly PassTime clock = new();
    private readonly FileRoleJournal roles;
    private readonly Replica first;
    private readonly Replica second;
    private (PersonalTokenId Id, TokenFingerprint Fingerprint)? token;
    private Exception? refusal;
    private int accepted;

    public TokenLimitsSteps()
    {
        roles = new FileRoleJournal(directory);
        (first, second) = (new Replica(directory, clock), new Replica(directory, clock));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^(?:que )?nous sommes le (\S+) à (\S+)$")]
    [When(@"^nous sommes le (\S+) à (\S+)$")]
    public void At(string day, string time) => clock.Now = InstantOf(day, time);

    [Given(@"^(?:que )?Karim est Contributeur de checkout$")]
    public Task Contributes() => new DecideSpaceRoleUseCase(roles, clock, SignedInUser.Administrator()).HandleAsync(
        new DecideSpaceRoleCommand(new RoleDecisionId(Guid.NewGuid()), Checkout, new RoleChoice(PersonEmail.Named(AddressOf(Karim))!, SpaceRole.Contributor), "Nadia"), Token);

    [When(@"^Karim demande un jeton de (\d+) jours pour checkout$")]
    public async Task Asks(int days)
    {
        var drawn = (Id: new PersonalTokenId(Guid.NewGuid()), PersonalTokenText.Of(RandomNumberGenerator.GetBytes(PersonalTokenText.RandomBytes)).Fingerprint());
        var person = SignedInAs(OnTheWebPage(Karim));
        refusal = await Record.ExceptionAsync(() => new CreatePersonalTokenUseCase(first.Tokens, first.Policies, person, clock, SignedInUser.MemberOf(Checkout.Value))
            .HandleAsync(new CreatePersonalTokenCommand(drawn.Id, drawn.Item2, new TypedToken("poste de Karim", Checkout.Value, "reading", days)), Token));
        token = refusal is null ? drawn : token;
    }

    [Given(@"^(?:que )?Karim a créé, connecté à Foundry pour la dernière fois, un jeton de (\d+) jours pour checkout$")]
    public async Task Created(int days)
    {
        await Asks(days);
        Assert.Null(refusal);
    }

    // Foundry then took up to a year: the line it wrote says a last day that no token is given any more.
    [Given(@"^(?:que )?Karim avait créé, avant cette limite, un jeton de (\d+) jours$")]
    public async Task CreatedBefore(int days)
    {
        await Created(90);
        var kept = await File.ReadAllTextAsync(Journal, Token);
        var former = kept.Replace(LastDayAfter(90), LastDayAfter(days), StringComparison.Ordinal);
        Assert.NotEqual(kept, former);
        await File.WriteAllTextAsync(Journal, former, Token);
    }

    [Then(@"^il lit « (90 jours au plus) »$")]
    public void ReadsTheBound(string bound) => Assert.Contains(
        bound, French.Text(Assert.IsType<TokenDurationRefusedException>(refusal).Message, TokenDuration.Shortest, TokenDuration.Longest), StringComparison.Ordinal);

    [Then(@"^aucun jeton n'est créé$")]
    public async Task NothingCreated() => Assert.Empty(await first.Tokens.AllAsync(Token));

    [Then(@"^le jeton est créé$")]
    public async Task IsCreated() => Assert.Equal(token!.Value.Id, Assert.Single(await first.Tokens.AllAsync(Token)).Key.Id);

    [Given(@"^(?:qu'|que )?(?:il|elle) utilise son jeton le (\S+) à (\S+)$")]
    [When(@"^(?:qu')?il utilise son jeton le (\S+) à (\S+)$")]
    public Task Calls(string day, string time)
    {
        clock.Now = InstantOf(day, time);
        return CallAsync(first);
    }

    [When(@"^il utilise son jeton sur une autre réplique$")]
    public Task CallsElsewhere() => CallAsync(second);

    // Each call goes through what the page does for whoever asks: with the token, there is nobody signed in to read again.
    [When(@"^un script appelle Foundry avec ce jeton chaque jour jusqu'au (\S+)$")]
    public async Task CallsEveryDay(string day)
    {
        for (var last = InstantOf(day, "09:00:00"); clock.Now < last;)
        {
            clock.Now = clock.Now.AddDays(1);
            var caller = PersonalTokenIdentity.Of(await first.AcceptAsync(token!.Value.Fingerprint, Token), "preferred_username");
            await RefreshAsync(caller);
        }
    }

    [Given(@"^(?:que )?ce jeton a servi à (\d+) appels, tous le (\S+) à (\S+)$")]
    public async Task Served(int calls, string day, string time)
    {
        clock.Now = InstantOf(day, time);
        Assert.Equal(calls, await AcceptedOfAsync(calls));
    }

    [Given(@"^(?:que )?ce jeton qui dort est refusé à (\d+) appels, tous le (\S+) à (\S+)$")]
    public async Task Refused(int calls, string day, string time)
    {
        clock.Now = InstantOf(day, time);
        Assert.Equal(0, await AcceptedOfAsync(calls));
    }

    [When(@"^(\d+) appels arrivent ensemble avec ce jeton$")]
    public async Task AtOnce(int calls)
    {
        var outcomes = await Task.WhenAll(Enumerable.Range(0, calls).Select(_ => Task.Run(async () => await Record.ExceptionAsync(() => first.AcceptAsync(token!.Value.Fingerprint, Token)), Token)));
        Assert.All(outcomes, outcome => Assert.True(outcome is null or TooManyTokenCallsException, outcome?.ToString()));
        accepted = outcomes.Count(outcome => outcome is null);
    }

    [Then(@"^(\d+) sont acceptés$")]
    public void AcceptedAre(int expected) => Assert.Equal(expected, accepted);

    [When(@"^(?:que )?Karim se connecte à Foundry$")]
    public Task SignsIn() => RefreshAsync(OnTheWebPage(Karim));

    [Given(@"^(?:que )?Karim se connecte à Foundry le (\S+)$")]
    public Task SignsInOn(string day)
    {
        clock.Now = InstantOf(day, "09:00:00");
        return SignsIn();
    }

    [Given(@"^(?:que )?ce jeton (arrive à sa fin|est révoqué par Nadia)$")]
    public async Task Ended(string how)
    {
        if (how == "est révoqué par Nadia")
        {
            await NadiaRevokes();
        }
    }

    [When(@"^Nadia révoque ce jeton$")]
    public Task NadiaRevokes() => new RevokePersonalTokenUseCase(first.Tokens, SignedInAs(OnTheWebPage("nadia")), clock, SignedInUser.Administrator())
        .HandleAsync(new RevokePersonalTokenCommand(token!.Value.Id), Token);

    [Given(@"^(?:que )?le journal des jetons ne se lit plus$")]
    public Task Damaged() => File.AppendAllTextAsync(Journal, "{ torn }\n", Token);

    [Then(@"^l'appel est accepté$")]
    public void Accepted() => Assert.Null(refusal);

    [Given(@"^(?:que )?l'appel est refusé avec « ([^»]+) »$")]
    [Then(@"^l'appel est refusé avec « ([^»]+) »$")]
    public void RefusedWith(string message)
    {
        Assert.NotNull(refusal);
        Assert.StartsWith(message, French.Text(refusal.Message), StringComparison.Ordinal);
    }

    [Then(@"^il peut recommencer dans (\d+) secondes$")]
    public void AgainIn(int seconds) => Assert.Equal(seconds, Assert.IsType<TooManyTokenCallsException>(refusal).RetryAfterSeconds);

    [Then(@"^« Mes jetons » montre qu'il expire le (\S+)$")]
    public async Task EndsInTheirList(string day) => Assert.Equal((DayOf(day), false), Assert.Single((await MineAsync()).Tokens.Select(one => (one.ExpiresOn, one.Expired))));

    [Then(@"^les jetons de l'instance montrent qu'il expire le (\S+)$")]
    public async Task EndsInTheOther(string day) => Assert.Equal(DayOf(day), (await OfTheInstanceAsync()).ExpiresOn);

    [Then(@"^« Mes jetons » (montre encore|ne montre plus) ce jeton$")]
    public async Task Told(string how) => Assert.Equal(how == "montre encore" ? 1 : 0, (await MineAsync()).Tokens.Count);

    [Then(@"^les jetons de l'instance (le montrent|ne le montrent pas) en sommeil$")]
    public async Task AsleepInTheirs(string how) => Assert.Equal(how == "le montrent", (await OfTheInstanceAsync()).Asleep);

    [Then(@"^« Mes jetons », tant que sa connexion n'est pas gardée, le montre en sommeil$")]
    public async Task AsleepInTheOwn() => Assert.True(Assert.Single((await MineAsync()).Tokens).Asleep);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Journal => Path.Combine(directory, ".access", "personal-tokens.jsonl");

    private static DateTimeOffset InstantOf(string day, string time) => DateTimeOffset.Parse($"{day}T{time}Z", CultureInfo.InvariantCulture);

    private static DateOnly DayOf(string day) => DateOnly.Parse(day, CultureInfo.InvariantCulture);

    private static string AddressOf(string person) => person + "@acme.example";

    private string LastDayAfter(int days) => $"\"lastDay\":\"{clock.Now.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}\"";

    private static ClaimsPrincipal OnTheWebPage(string person) => new(new ClaimsIdentity(
        [
            new("iss", "https://id.acme.example"), new("sub", person), new("preferred_username", person),
            new(ClaimsUserAuthorization.EmailClaim, AddressOf(person)), new(ClaimsUserAuthorization.EmailVerifiedClaim, "true"),
        ], "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    private PersonSignedIn SignedInAs(ClaimsPrincipal person) => new(() => person, () => clock.Now, SignedInUser.MemberOf(), clock);

    /// <summary>What every request of someone does once signed in: their identity just read is kept, when it is that of the web page.</summary>
    private Task RefreshAsync(ClaimsPrincipal person) => new RefreshPersonReadingUseCase(second.Tokens, SignedInAs(person), SignedInUser.MemberOf())
        .HandleAsync(new RefreshPersonReadingCommand(new PersonId("https://id.acme.example", Karim)), Token);

    private async Task CallAsync(Replica replica) => refusal = await Record.ExceptionAsync(() => replica.AcceptAsync(token!.Value.Fingerprint, Token));

    private async Task<int> AcceptedOfAsync(int calls)
    {
        var outcomes = new List<Exception?>(calls);
        for (var call = 0; call < calls; call++)
        {
            await CallAsync(first);
            outcomes.Add(refusal);
        }

        return outcomes.Count(outcome => outcome is null);
    }

    private Task<PersonalTokensViewModel> MineAsync() =>
        new ListPersonalTokensUseCase(new IssuedTokenSources(first.Tokens, first.Uses, first.Tokens), first.Policies, SignedInAs(OnTheWebPage(Karim)), clock).HandleAsync(Token);

    private async Task<PersonalTokenViewModel> OfTheInstanceAsync() => Assert.Single((await new ListInstanceTokensUseCase(
        new IssuedTokenSources(first.Tokens, first.Uses, first.Tokens), SignedInAs(OnTheWebPage("nadia")), clock, SignedInUser.Administrator()).HandleAsync(Token)).Tokens).Token;

    /// <summary>What one replica holds: its own stores, on the files both share, and the calls it counted.</summary>
    private sealed class Replica(string directory, TimeProvider clock)
    {
        private readonly TokenCallsOfTheMinute calls = new();

        public ReadablePersonalTokens Tokens { get; } = new(new FilePersonalTokens(directory), new FilePersonReadings(directory), _ => { });

        public TokenPolicyJournal Policies { get; } = new(new FileTokenPolicyLines(directory), _ => { });

        public RememberedTokenUses Uses { get; } = new(new FileTokenUses(directory), _ => { });

        /// <summary>A call as the entry point takes it.</summary>
        public async Task<TokenBearer> AcceptAsync(TokenFingerprint token, CancellationToken cancellationToken)
        {
            var (pass, call) = (PassId.New(), new TokenCall(token, clock.GetUtcNow()));
            new CountTokenCallUseCase(calls).Handle(new CountTokenCallCommand(pass, call));
            try
            {
                return await new IdentifyTokenBearerUseCase(Tokens, Tokens, Policies, clock).HandleAsync(new IdentifyTokenBearerQuery(token), cancellationToken);
            }
            catch
            {
                new GiveBackTokenCallUseCase(calls).Handle(new GiveBackTokenCallCommand(pass, call));
                throw;
            }
        }
    }
}
