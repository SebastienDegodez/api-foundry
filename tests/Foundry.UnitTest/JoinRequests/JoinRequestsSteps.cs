using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.TeamContext;
using Reqnroll;

// Bindings of join-requests.feature (A2.10, A2.11, A3.4): the requests, the roles and the spaces are kept in the real files; each person is
// read from the claims of their identity, with the roles in force when they ask, as a request does.
namespace Foundry.UnitTest.JoinRequests;

[Binding]
[Scope(Tag = "join-requests")]
public sealed class JoinRequestsSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string Administrators = "foundry-admins";
    private const string Waiting = "Demande en attente";

    private static readonly Dictionary<string, SpaceRole> Roles = new()
    {
        ["Lecteur"] = SpaceRole.Reader,
        ["Contributeur"] = SpaceRole.Contributor,
        ["Administrateur d'espace"] = SpaceRole.Administrator,
        ["Administratrice d'espace"] = SpaceRole.Administrator,
    };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-join-requests-").FullName;
    private readonly PassTime clock = new() { Now = At("2026-12-25") };
    private readonly FileRoleJournal roles;
    private readonly FileSpaceJournal spaces;
    private readonly JoinRequestJournal requests;
    private readonly Dictionary<string, Claim[]> unverified = [];
    private readonly Dictionary<string, string> groups = new() { ["Nadia"] = Administrators };
    private JoinableSpacesViewModel? offered;
    private JoinRequestId? request;
    private Exception? refusal;

    public JoinRequestsSteps()
    {
        roles = new FileRoleJournal(directory);
        spaces = new FileSpaceJournal(directory);
        requests = new JoinRequestJournal(new FileJoinRequestLines(directory, roles), reason => Assert.Fail(reason));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^les espaces (\S+), affiché « (.+) », et (\S+), affiché « (.+) »$")]
    public async Task Spaces(string first, string firstName, string second, string secondName)
    {
        await Created(first, firstName);
        await Created(second, secondName);
    }

    [Given(@"^l'espace (\S+), affiché « (.+) », sans administrateur$")]
    public Task Created(string space, string name) => new CreateTeamSpaceUseCase(spaces, Existing(), clock, SignedInUser.Administrator())
        .HandleAsync(new CreateTeamSpaceCommand(NewId(), new TypedSpace(space, name), "Nadia"), Token);

    [Given(@"^(?:que |qu')?(\S+) est (Lecteur|Contributeur|Administrateur d'espace|Administratrice d'espace) de (\S+)$")]
    public Task Holds(string person, string role, string space) => DecideAsync("Nadia", PersonEmail.Named(AddressOf(person))!, Roles[role], space);

    [Given(@"^(?:que )?le groupe (\S+) est Administrateur d'espace de (\S+)$")]
    public Task GroupHolds(string group, string space) => DecideAsync("Nadia", GroupName.Named(group)!, SpaceRole.Administrator, space);

    [Given(@"^(?:que )?(\S+) est du groupe (\S+)$")]
    public void IsInTheGroup(string person, string group) => groups[person] = group;

    [Given(@"^(?:que )?des exemples sont gardés pour l'espace (\S+)$")]
    public void Kept(string space) => Directory.CreateDirectory(Path.Combine(directory, space));

    [Given(@"^(?:que )?plus rien n'est gardé pour l'espace (\S+)$")]
    public void NoLongerKept(string space) => Directory.Delete(Path.Combine(directory, space));

    [Given(@"^(?:que )?l'adresse de (\S+) est (non vérifiée|passée sous silence)$")]
    public void Unverified(string person, string state) =>
        unverified[person] = state == "non vérifiée" ? [new Claim(ClaimsUserAuthorization.EmailVerifiedClaim, "false")] : [];

    [Given(@"^la demande de (\S+) en attente pour (\S+)$")]
    [When(@"^(\S+) demande à rejoindre (\S+)$")]
    public async Task Ask(string person, string space)
    {
        await TryToAsk(person, space);
        Assert.Null(refusal);
    }

    [When(@"^(\S+) demande à rejoindre (\S+) le (\S+)$")]
    public Task AskOn(string person, string space, string day)
    {
        clock.Now = At(day);
        return Ask(person, space);
    }

    [Given(@"^(?:que )?(\S+) a fait puis retiré (\d+) demandes pour (\S+) le (\S+)$")]
    public async Task AskedAndWithdrew(string person, int times, string space, string day)
    {
        clock.Now = At(day);
        for (var asked = 0; asked < times; asked++)
        {
            await Ask(person, space);
            await Withdraw(person, space);
        }
    }

    [When(@"^(\S+) tente (?:encore )?de demander à rejoindre (\S+)$")]
    public Task TryToAsk(string person, string space) => AskAsync(IdentityOf(person), space);

    [When(@"^Claire tente de demander à rejoindre (\S+) (avec un jeton personnel|par un agent|pour une entreprise partenaire)$")]
    public Task TryToAskOtherwise(string space, string way) => AskAsync(IdentityBy("Claire", way), space);

    [When(@"^(\S+) retire sa demande pour (\S+)$")]
    public async Task Withdraw(string person, string space)
    {
        var mine = (await OfferedToAsync(person)).Spaces.Single(one => one.Space == space).Request!.Id;
        await WithdrawAsync(IdentityOf(person), new JoinRequestId(mine));
        Assert.Null(refusal);
    }

    [When(@"^Karim tente de retirer la demande de Claire$")]
    public Task TryToWithdrawAnother() => WithdrawAsync(IdentityOf("Karim"), request!);

    [When(@"^Claire tente de retirer sa demande pour une entreprise partenaire$")]
    public Task TryToWithdrawAsAPartner() => WithdrawAsync(IdentityBy("Claire", "pour une entreprise partenaire"), request!);

    [When(@"^(\S+) l'accepte le (\S+) sans changer le rôle proposé$")]
    public async Task AcceptAsProposed(string person, string day)
    {
        clock.Now = At(day);
        await AcceptAsync(person, null);
        Assert.Null(refusal);
    }

    [When(@"^(\S+) l'accepte avec le rôle (.+)$")]
    public async Task AcceptAs(string person, string role)
    {
        await AcceptAsync(person, Roles[role]);
        Assert.Null(refusal);
    }

    [When(@"^(\S+) tente de l'accepter$")]
    public Task TryToAccept(string person) => AcceptAsync(person, SpaceRole.Administrator);

    [When(@"^(Inès) tente de (l'accepter|la refuser) (avec un jeton personnel|par un agent)$")]
    public Task TryToAnswerOtherwise(string person, string answer, string way) => AnswerAsync(answer, IdentityBy(person, way), person);

    // A service account signed in with its own token, as the page is without the server-side session: a name and a date, no address.
    [When(@"^un compte de service des administrateurs de l'instance tente de (l'accepter|la refuser)$")]
    public Task TryToAnswerAsAService(string answer)
    {
        unverified["foundry-ci"] = [];
        return AnswerAsync(answer, IdentityOf("foundry-ci", new Claim(ClaimsUserAuthorization.GroupsClaim, Administrators)), "foundry-ci");
    }

    [When(@"^(\S+) la refuse$")]
    public async Task Refuse(string person)
    {
        await TryToRefuse(person);
        Assert.Null(refusal);
    }

    [When(@"^(\S+) tente de la refuser$")]
    public Task TryToRefuse(string person) => RefuseAsync(IdentityOf(person), person);

    [When(@"^Inès donne directement à (\S+) le rôle (\S+) de (\S+)$")]
    public Task GiveDirectly(string person, string role, string space) => DecideAsync("Inès", PersonEmail.Named(AddressOf(person))!, Roles[role], space);

    [When(@"^Inès retire à (\S+) son rôle dans (\S+)$")]
    public Task WithdrawRole(string person, string space) => DecideAsync("Inès", PersonEmail.Named(AddressOf(person))!, null, space);

    [When(@"^(\S+) ouvre la liste des espaces à rejoindre$")]
    public async Task OpenSpaces(string person) => offered = await OfferedToAsync(person);

    [Then(@"^elle y lit « (.+) »$")]
    public void Offered(string names) => Assert.Equal(names, string.Join(", ", offered!.Spaces.Select(space => space.DisplayName)));

    [Then(@"^il lit que son adresse n'est pas vérifiée, et aucun espace$")]
    public void NotVerified()
    {
        Assert.Null(offered!.Address);
        Assert.Empty(offered.Spaces);
    }

    [Then(@"^(\S+) lit « (Demande en attente|Demande refusée) » pour (\S+)$")]
    public async Task Reads(string person, string standing, string space)
    {
        var read = await OfferedToAsync(person);
        Assert.Equal(AddressOf(person), read.Address);
        Assert.Equal(standing == Waiting ? JoinStanding.Waiting : JoinStanding.Refused, read.Spaces.Single(one => one.Space == space).Request?.Standing);
    }

    [Then(@"^(\S+) ne lit plus de demande pour (\S+)$")]
    public async Task ReadsNoRequest(string person, string space) => Assert.Null((await OfferedToAsync(person)).Spaces.Single(one => one.Space == space).Request);

    [Then(@"^(\S+) ne voit plus l'espace (\S+)$")]
    public async Task NoLongerOffered(string person, string space) => Assert.DoesNotContain(space, (await OfferedToAsync(person)).Spaces.Select(one => one.Space));

    [Then(@"^Inès voit la demande de (\S+) pour paiements, avec le rôle Contributeur proposé$")]
    public async Task SeesWithTheRole(string person)
    {
        var seen = Assert.Single((await RequestsForAsync("Inès")).Requests);
        Assert.Equal(("paiements", "Équipe Paiements", person, AddressOf(person), clock.Now, SpaceRole.Contributor, false),
            (seen.Space, seen.DisplayName, seen.Person, seen.Address, seen.At, seen.ProposedRole, seen.WithoutAdministrator));
    }

    [Then(@"^(\S+) voit la demande de (\S+) pour (\S+?)(, signalée sans administrateur|)$")]
    public async Task Sees(string administrator, string person, string space, string alone)
    {
        var seen = Assert.Single((await RequestsForAsync(administrator)).Requests);
        Assert.Equal((space, person, alone.Length > 0), (seen.Space, seen.Person, seen.WithoutAdministrator));
    }

    [Then(@"^Inès lit la demande de (\S+), puis celle de (\S+)$")]
    public async Task ReadsInOrder(string first, string second) => Assert.Equal([first, second], (await RequestsForAsync("Inès")).Requests.Select(one => one.Person));

    [Then(@"^(\S+) voit (\d+) demande$")]
    public async Task SeesAsMany(string administrator, int count) => Assert.Equal(count, (await RequestsForAsync(administrator)).Requests.Count);

    [Then(@"^(\S+) ne voit aucune demande$")]
    public async Task SeesNone(string administrator)
    {
        var seen = await RequestsForAsync(administrator);
        Assert.True(seen.Answerable);
        Assert.Empty(seen.Requests);
    }

    [Then(@"^(\S+) ne voit aucune demande et ne peut répondre à aucune$")]
    public async Task AnswersNone(string person)
    {
        var seen = await RequestsForAsync(person);
        Assert.False(seen.Answerable);
        Assert.Empty(seen.Requests);
    }

    [Then(@"^(\S+) est (Lecteur|Contributeur) de (\S+)$")]
    public async Task IsIn(string person, string role, string space)
    {
        var rights = await RightsOfAsync(IdentityOf(person));
        Assert.Contains(new TeamSpaceId(space), rights.TeamSpaces());
        Assert.Equal(Roles[role] == SpaceRole.Contributor, rights.ChangeableTeamSpaces().Contains(new TeamSpaceId(space)));
        Assert.DoesNotContain(new TeamSpaceId(space), rights.AdministeredTeamSpaces());
    }

    [Then(@"^(\S+) n'a aucun rôle dans (\S+)$")]
    public async Task HasNoRole(string person, string space) => Assert.DoesNotContain(new TeamSpaceId(space), (await RightsOfAsync(IdentityOf(person))).TeamSpaces());

    [Then(@"^le journal des rôles de (\S+) affiche « (.+) »$")]
    public async Task JournalShows(string space, string expected)
    {
        var (change, trace) = (await roles.ReadAsync(new TeamSpaceId(space), Token)).Journal()[0];
        Assert.Equal(expected, $"{trace.Person} · {trace.At.ToString(Day, CultureInfo.InvariantCulture)} · {change.Holder.Value} : {TextOf(change.Role.From)} → {TextOf(change.Role.To)}");
    }

    [Then(@"^\S+ lit que cette demande n'attend plus de réponse$")]
    public void NotWaiting() => Assert.IsType<JoinRequestNotWaitingException>(refusal);

    [Then(@"^la réponse est refusée car il faut se connecter à la page web$")]
    public void AnsweredFromTheWebPage() => Assert.IsType<WebSignInRequiredException>(refusal);

    [Then(@"^la réponse est refusée car aucune adresse vérifiée ne dit qui répond$")]
    public void AnsweredByAPerson() => Assert.IsType<AddressNotVerifiedException>(refusal);

    [Then(@"^le retrait est refusé car un partenaire n'est pas une personne de l'instance$")]
    public void PartnerRefused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then(@"^sa demande est refusée car une autre est déjà en attente$")]
    public void AlreadyWaiting() => Assert.IsType<JoinRequestAlreadyWaitingException>(refusal);

    [Then(@"^sa demande est refusée car son adresse n'est pas vérifiée$")]
    public void AddressRefused() => Assert.IsType<AddressNotVerifiedException>(refusal);

    [Then(@"^sa demande est refusée car elle est déjà dans cet espace$")]
    public void AlreadyInside() => Assert.IsType<AlreadyInTeamSpaceException>(refusal);

    [Then(@"^sa demande est refusée car Foundry ne connaît pas cet espace$")]
    public void Unknown() => Assert.IsType<SpaceUnknownException>(refusal);

    [Then(@"^sa demande est refusée car elle en a fait 10 en un jour$")]
    public void TooMany() => Assert.Equal(86_400, Assert.IsType<TooManyJoinRequestsException>(refusal).RetryAfterSeconds);

    [Then(@"^sa demande est refusée car elle doit se connecter à la page web$")]
    public void WebSignIn() => Assert.IsType<WebSignInRequiredException>(refusal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static DateTimeOffset At(string day) => DateTimeOffset.Parse(day + "T09:00:00Z", CultureInfo.InvariantCulture);

    private static string AddressOf(string person) => person.ToLowerInvariant().Replace('è', 'e') + "@acme.example";

    private static string TextOf(SpaceRole? role) => role is { } held ? Roles.First(one => one.Value == held).Key : "aucun";

    /// <summary>The identity of the person as their provider writes it, the case of their address included; Nadia administers the instance.</summary>
    private ClaimsPrincipal IdentityOf(string person, params Claim[] more) => new(new ClaimsIdentity(
        [
            new("iss", "https://id.acme.example"), new("sub", person), new("preferred_username", person), new(ClaimsUserAuthorization.EmailClaim, AddressOf(person).ToUpperInvariant()),
            .. unverified.GetValueOrDefault(person) ?? [new Claim(ClaimsUserAuthorization.EmailVerifiedClaim, "true")],
            .. groups.TryGetValue(person, out var group) ? [new Claim(ClaimsUserAuthorization.GroupsClaim, group)] : Array.Empty<Claim>(), .. more,
        ], "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    /// <summary>The same person through something else than the web page: their rights are read, and they are not there.</summary>
    private ClaimsPrincipal IdentityBy(string person, string way) => way switch
    {
        "avec un jeton personnel" => PersonalTokenIdentity.Of(new TokenBearer(
            new IdentifiedPerson(new PersonId("https://id.acme.example", person), new PersonStanding(person, [PersonEmail.Named(AddressOf(person))!])),
            new TokenScope(new TeamSpaceId("checkout"), TokenAbility.Proposal)), "preferred_username"),
        "par un agent" => IdentityOf(person, new Claim(ClaimsUserAuthorization.ConsentClaim, "checkout")),
        _ => IdentityOf(person, new Claim(ClaimsUserAuthorization.PartnerClaim, "partner:lumen-bank")),
    };

    private static ClaimsUserAuthorization RightsOf(ClaimsPrincipal person, InstanceRoles held) =>
        new(() => person, Administrators, () => PartnerCompanies.None, () => InstanceRights.Of(held, []));

    private async Task<IUserAuthorization> RightsOfAsync(ClaimsPrincipal person) => RightsOf(person, await roles.ReadAllAsync(Token));

    private PersonSignedIn SignedInAs(ClaimsPrincipal person) => new(() => person, () => clock.Now, RightsOf(person, InstanceRoles.Undecided), clock);

    private ExistingSpaces Existing() => new(roles, new FileApiRightJournal(directory), new DeclaredTeamSpaces(SettingsAlone.Of(null, null), new FileSystemTeamSpaceFolders(directory)),
        new FileStateSpaces(directory), Administrators, reason => Assert.Fail(reason));

    private SpacesToJoin ToJoin() => new(spaces, Existing());

    private Task DecideAsync(string by, RoleHolder holder, SpaceRole? role, string space) => new DecideSpaceRoleUseCase(roles, clock, SignedInUser.Administrator())
        .HandleAsync(new DecideSpaceRoleCommand(NewId(), new TeamSpaceId(space), new RoleChoice(holder, role), by), Token);

    private async Task AskAsync(ClaimsPrincipal person, string space)
    {
        var id = new JoinRequestId(Guid.NewGuid());
        var ask = new AskToJoinUseCase(requests, ToJoin(), SignedInAs(person), clock, await RightsOfAsync(person));
        refusal = await Record.ExceptionAsync(() => ask.HandleAsync(new AskToJoinCommand(id, new TeamSpaceId(space)), Token));
        request = refusal is null ? id : request;
    }

    private async Task WithdrawAsync(ClaimsPrincipal caller, JoinRequestId asked)
    {
        var withdraw = new WithdrawJoinRequestUseCase(requests, SignedInAs(caller), clock, await RightsOfAsync(caller));
        refusal = await Record.ExceptionAsync(() => withdraw.HandleAsync(new WithdrawJoinRequestCommand(asked), Token));
    }

    private Task AnswerAsync(string answer, ClaimsPrincipal caller, string person) =>
        answer == "l'accepter" ? AcceptAsync(caller, person, SpaceRole.Administrator) : RefuseAsync(caller, person);

    private Task AcceptAsync(string person, SpaceRole? role) => AcceptAsync(IdentityOf(person), person, role);

    private async Task RefuseAsync(ClaimsPrincipal caller, string person)
    {
        var refuse = new RefuseJoinRequestUseCase(requests, SignedInAs(caller), clock, await RightsOfAsync(caller));
        refusal = await Record.ExceptionAsync(() => refuse.HandleAsync(new RefuseJoinRequestCommand(request!, person), Token));
    }

    private async Task AcceptAsync(ClaimsPrincipal caller, string person, SpaceRole? role)
    {
        var accept = new AcceptJoinRequestUseCase(requests, ToJoin(), SignedInAs(caller), clock, await RightsOfAsync(caller));
        refusal = await Record.ExceptionAsync(() => accept.HandleAsync(new AcceptJoinRequestCommand(NewId(), request!, role, person), Token));
    }

    private async Task<JoinableSpacesViewModel> OfferedToAsync(string person)
    {
        var caller = IdentityOf(person);
        return await new ListJoinableSpacesUseCase(requests, ToJoin(), SignedInAs(caller), await RightsOfAsync(caller)).HandleAsync(Token);
    }

    private async Task<JoinRequestsViewModel> RequestsForAsync(string person) =>
        await new ListJoinRequestsUseCase(requests, ToJoin(), await RightsOfAsync(IdentityOf(person))).HandleAsync(Token);
}
