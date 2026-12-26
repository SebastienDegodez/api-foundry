using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;
using Foundry.UnitTest.ApiChanges;
using Reqnroll;

// Bindings of trusted-forges.feature (EP-007): each caller is read from the claims of their identity, as a request does; the journal and the
// issuers are in memory, since their adapters have tests of their own.
namespace Foundry.UnitTest.TrustedForges;

[Binding]
[Scope(Tag = "trusted-forges")]
public sealed class TrustedForgesSteps
{
    private const string Day = "yyyy-MM-dd";
    private const string Contoso = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913";
    private const string Administrators = "foundry-admins";

    private readonly PassTime clock = new() { Now = At("2026-12-25") };
    private readonly KeptJournal journal = new();
    private readonly Issuers issuers = new();
    private TrustedForgesViewModel? read;
    private Exception? refusal;

    [Given(@"^(?:que )?contoso déclarée$")]
    public Task DeclaredAlready() => DeclareAsync("Thomas", "contoso", Contoso);

    [Given(@"^(?:que )?l'émetteur de (\S+) (n'existe pas|ne répond pas|est celui d'une autre organisation)$")]
    public void IssuerIs(string organisation, string state) => issuers.Refusing[organisation] = state switch
    {
        "n'existe pas" => new ForgeOrganisationNotFoundException(),
        "ne répond pas" => new ForgeIssuerUnreachableException(),
        _ => new ForgeIssuerMismatchException(),
    };

    [Given(@"^(?:que )?Nadia déclare contoso pendant que Foundry interroge l'émetteur pour Thomas$")]
    public void DeclaredMeanwhile() => issuers.Meanwhile = () => DeclareAsync("Nadia", "contoso", Contoso);

    [Given(@"^(?:que )?l'émetteur met (\d+) secondes à répondre$")]
    public void IssuerIsSlow(int seconds) => issuers.Meanwhile = () =>
    {
        clock.Now = clock.Now.AddSeconds(seconds);
        return Task.CompletedTask;
    };

    [Given(@"^(?:que )?le journal ne se lit plus$")]
    public void Unreadable() => journal.Damaged = true;

    [When(@"^(Thomas|Nadia) déclare (\S+) avec l'identifiant (\S+) le (\S+)$")]
    public Task DeclareOn(string person, string name, string identifier, string day)
    {
        clock.Now = At(day);
        return DeclareAsync(person, name, identifier);
    }

    [When(@"^Thomas déclare « contoso » avec l'identifiant, des espaces autour des deux$")]
    public Task DeclareWithSpaces() => DeclareAsync("Thomas", "  contoso ", $" {Contoso}  ");

    [When(@"^Thomas tente de déclarer (\S+) avec l'identifiant ([^« ]+)$")]
    [When(@"^Thomas tente de déclarer « (.*) » avec l'identifiant « (.*) »$")]
    public Task TryToDeclareAs(string name, string identifier) => TryAsync("Thomas", caller => DeclaringAsync(caller, name, identifier));

    [When(@"^(.+) tente de déclarer contoso$")]
    public Task TryToDeclare(string who) => TryAsync(who, caller => DeclaringAsync(caller, "contoso", Contoso));

    [When(@"^(.+) tente de retirer contoso$")]
    public Task TryToWithdraw(string who) => TryAsync(who, WithdrawingAsync);

    [When(@"^(.+) tente de lire la liste$")]
    public Task TryToRead(string who) => TryAsync(who, ReadAsync);

    [When(@"^Thomas la retire le (\S+)$")]
    public Task Withdraw(string day)
    {
        clock.Now = At(day);
        return WithdrawingAsync(CallerOf("Thomas"));
    }

    [Then(@"^il lit « (Azure DevOps .+) »$")]
    public async Task Reads(string line)
    {
        var forge = Assert.Single((await ListedAsync()).Forges);
        Assert.Equal(line, $"{forge.Forge} · {forge.Name} · {forge.Issuer} · déclarée par {forge.Person}");
        Assert.Equal((Contoso, clock.Now), (forge.Organisation, forge.At));
    }

    [Then(@"^le journal affiche « (\S+) · (\S+) · (\S+) (déclarée|retirée) »$")]
    public async Task JournalShows(string person, string day, string name, string done)
    {
        var last = (await ListedAsync()).Decisions[0];
        Assert.Equal((person, day, name, Contoso, done == "déclarée"), (last.Person, last.At.ToString(Day, CultureInfo.InvariantCulture), last.Name, last.Organisation, last.Declared));
    }

    [Then(@"^c'est refusé : (.+)$")]
    public void Refused(string why) => Assert.Equal(why, refusal switch
    {
        NotAnAdministratorException => "administrateur requis",
        WebSignInRequiredException => "connexion à la page requise",
        ForgeOrganisationNotFoundException => "organisation introuvable",
        ForgeIssuerUnreachableException => "émetteur injoignable",
        ForgeIssuerMismatchException => "autre émetteur",
        ForgeOrganisationNotDeclaredException => "organisation non déclarée",
        ForgeOrganisationAlreadyDeclaredException already => "déjà déclarée sous le nom " + already.Declared.Value,
        ForgeOrganisationNameTakenException taken => "nom déjà pris par " + taken.Holder.Id.Text,
        ForgeOrganisationIdUnreadableException => "identifiant illisible",
        ForgeOrganisationNameUnreadableException => "nom illisible",
        TrustedForgesUnreadableException => "journal illisible",
        _ => refusal?.ToString() ?? "accepté",
    });

    [Then(@"^contoso ne figure pas dans la liste$")]
    public async Task NotListed() => Assert.Empty((await ListedAsync()).Forges);

    [Then(@"^contoso figure dans la liste$")]
    [Then(@"^la liste ne montre que contoso$")]
    public async Task Listed() => Assert.Equal("contoso", Assert.Single((await ListedAsync()).Forges).Name);

    [Then(@"^rien n'est enregistré$")]
    public void NothingKept() => Assert.Empty(journal.Decisions);

    [Then(@"^aucun émetteur n'a été interrogé$")]
    public void NoIssuerAsked() => Assert.Empty(issuers.Asked);

    [Then(@"^l'émetteur a été interrogé (\d+) fois$")]
    public void IssuerAsked(int times) => Assert.Equal(times, issuers.Asked.Count(asked => asked == Contoso));

    [Then(@"^la liste montre dans l'ordre « (.+) »$")]
    public async Task ListedInOrder(string names) => Assert.Equal(names, string.Join(", ", (await ListedAsync()).Forges.Select(forge => forge.Name)));

    [Then(@"^le journal montre dans l'ordre « (.+) »$")]
    public async Task JournalInOrder(string names) => Assert.Equal(names, string.Join(", ", (await ListedAsync()).Decisions.Select(decision => decision.Name)));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DateTimeOffset At(string day) => DateTimeOffset.Parse(day + "T09:00:00Z", CultureInfo.InvariantCulture);

    private async Task TryAsync(string who, Func<Caller, Task> asked) => refusal = await Record.ExceptionAsync(() => asked(CallerOf(who)));

    private Task DeclareAsync(string person, string name, string identifier) => DeclaringAsync(CallerOf(person), name, identifier);

    private Task DeclaringAsync(Caller caller, string name, string identifier) => new DeclareForgeOrganisationUseCase(journal, issuers, caller.SignedIn, clock, caller.Rights)
        .HandleAsync(new DeclareForgeOrganisationCommand(new RoleDecisionId(Guid.NewGuid()), new TypedForgeOrganisation(name, identifier)), Token);

    private Task WithdrawingAsync(Caller caller) => new WithdrawForgeOrganisationUseCase(journal, caller.SignedIn, clock, caller.Rights)
        .HandleAsync(new WithdrawForgeOrganisationCommand(new RoleDecisionId(Guid.NewGuid()), ForgeOrganisationId.Read(Contoso)!), Token);

    private async Task ReadAsync(Caller caller) => read = await new ListTrustedForgesUseCase(journal, issuers, caller.SignedIn, caller.Rights).HandleAsync(Token);

    private async Task<TrustedForgesViewModel> ListedAsync()
    {
        await ReadAsync(CallerOf("Thomas"));
        return read!;
    }

    private Caller CallerOf(string who)
    {
        var identity = who switch
        {
            "Thomas" or "Nadia" => IdentityOf(who, Administrators),
            "Thomas, hors de la page web" => IdentityOf("Thomas", Administrators),
            "un agent de Thomas" => IdentityOf("Thomas", Administrators, new Claim(ClaimsUserAuthorization.ConsentClaim, "payments-team")),
            "un partenaire du groupe des administrateurs" => IdentityOf("Marc", Administrators, new Claim(ClaimsUserAuthorization.PartnerClaim, "partner:lumen-bank")),
            "Thomas, avec un jeton personnel" => PersonalTokenIdentity.Of(new TokenBearer(
                new IdentifiedPerson(new PersonId("https://id.acme.example", "Thomas"), new PersonStanding("Thomas", [GroupName.Named(Administrators)!])),
                new TokenScope(new TeamSpaceId("payments-team"), TokenAbility.Proposal)), "preferred_username"),
            "Inès, qui gère acme-payments" => IdentityOf("Inès", "payments-team"),
            _ => throw new ArgumentOutOfRangeException(nameof(who), who, "nobody of these scenarios"),
        };
        var rights = new ClaimsUserAuthorization(() => identity, Administrators, () => PartnerCompanies.None, () => InstanceRights.Undecided);
        DateTimeOffset? readAt = who.EndsWith("hors de la page web", StringComparison.Ordinal) ? null : clock.Now;
        return new Caller(rights, new PersonSignedIn(() => identity, () => readAt, rights, clock));
    }

    private static ClaimsPrincipal IdentityOf(string person, string group, params Claim[] more) => new(new ClaimsIdentity(
        [new("iss", "https://id.acme.example"), new("sub", person), new("preferred_username", person), new(ClaimsUserAuthorization.GroupsClaim, group), .. more],
        "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    private sealed record Caller(IUserAuthorization Rights, IPersonSignedIn SignedIn);

    /// <summary>The journal in memory; damaged, it answers nobody.</summary>
    private sealed class KeptJournal : IForgeTrustJournalGateway
    {
        public List<ForgeTrustDecision> Decisions { get; } = [];

        public bool Damaged { get; set; }

        public Task<Domain.Access.TrustedForges> ReadAsync(CancellationToken cancellationToken) => Damaged
            ? throw new TrustedForgesUnreadableException(new InvalidDataException())
            : Task.FromResult(Domain.Access.TrustedForges.Of([.. Decisions]));

        public async Task RecordAsync(RoleDecisionId id, Func<Domain.Access.TrustedForges, ForgeTrustDecision> decide, CancellationToken cancellationToken) =>
            Decisions.Add(decide(await ReadAsync(cancellationToken)));
    }

    /// <summary>The issuers of Azure DevOps: every organisation has one, but those refused.</summary>
    private sealed class Issuers : IForgeIssuersGateway
    {
        public Dictionary<string, Exception> Refusing { get; } = [];

        public List<string> Asked { get; } = [];

        /// <summary>What happens once while the next issuer is asked.</summary>
        public Func<Task>? Meanwhile { get; set; }

        public string AddressOf(ForgeOrganisationId organisation) => "https://vstoken.dev.azure.com/" + organisation.Text;

        public async Task RequireAsync(ForgeOrganisationId organisation, CancellationToken cancellationToken)
        {
            Asked.Add(organisation.Text);
            if (Refusing.TryGetValue(organisation.Text, out var refused))
            {
                throw refused;
            }

            var meanwhile = Meanwhile;
            Meanwhile = null;
            await (meanwhile?.Invoke() ?? Task.CompletedTask);
        }
    }
}
