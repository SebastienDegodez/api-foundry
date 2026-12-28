using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.SharedKernel.Events;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Reqnroll;

// Bindings of api-claims.feature (A4.4, A4.5, A4.8, A4.9): the claims, the assignments, the repositories and the catalogue are kept in the
// real files; each person is read from the claims of their identity, with the roles in force when they ask, as a request does.
namespace Foundry.UnitTest.ApiClaims;

[Binding]
[Scope(Tag = "api-claims")]
public sealed class ApiClaimsSteps : IDisposable, IDomainEventPublisher, IPartnerCompaniesGateway, IApiClaimJournalGateway
{
    private const string Day = "yyyy-MM-dd";
    private const string Administrators = "foundry-admins";
    private const string UnknownOwner = "(propriétaire inconnu)";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-api-claims-").FullName;
    private readonly PassTime clock = new() { Now = At("2027-01-12") };
    private readonly RepositoryJournal repositories;
    private readonly ApiClaimJournal journal;
    private readonly Dictionary<string, CatalogueEntry> catalogued = [];
    private readonly Dictionary<string, PartnerCompany> companies = [];
    private readonly List<ApiAssignmentDecided> published = [];
    private readonly HashSet<string> forgotten = [];
    private Func<Task> meanwhile = () => Task.CompletedTask;
    private ApiClaimId? claim;
    private Exception? refusal;

    public ApiClaimsSteps()
    {
        repositories = new RepositoryJournal(new FileRepositoryLines(directory), ConfiguredTeamBindings.Of("checkout=acme/checkout-api", null), Assert.Fail);
        journal = new ApiClaimJournal(new FileApiClaimLines(directory, new FileAssignmentLines(directory)), repositories, Assert.Fail);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^les espaces paiements et checkout$")]
    public static void Spaces()
    {
    }

    [Given(@"^(?:que )?Claire et Paul sont Contributeurs de paiements, Léa Contributrice de checkout, Marc Lecteur de paiements$")]
    public async Task People()
    {
        await GiveAsync("Claire", "paiements", SpaceRole.Contributor);
        await GiveAsync("Paul", "paiements", SpaceRole.Contributor);
        await GiveAsync("Léa", "checkout", SpaceRole.Contributor);
        await GiveAsync("Marc", "paiements", SpaceRole.Reader);
        await GiveAsync(GroupName.Named("GRP-paiements")!, "paiements", SpaceRole.Contributor);
        await GiveAsync(GroupName.Named("GRP-checkout")!, "checkout", SpaceRole.Contributor);
    }

    [Given(@"^(\S+), importée de (\S+?)(?:, sans propriétaire)?$")]
    [When(@"^(\S+) est importée de (\S+), que les réglages rattachent à checkout$")]
    public Task Imported(string api, string repository) => PassAsync(api, [repository], []);

    [Given(@"^(\S+), importée de (\S+), privée$")]
    public async Task ImportedPrivate(string api, string repository)
    {
        await Imported(api, repository);
        await Private(api);
    }

    [When(@"^(\S+) devient privée$")]
    public Task Private(string api) => new FileVisibilityJournal(directory).RecordAsync(new ApiName(api), new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Léa", new TeamSpaceId("checkout")), clock.Now)), Token);

    [Given(@"^(\S+), dont l'importeur a perdu le lien à (\S+)$")]
    [When(@"^(\S+) perd le lien à (\S+)$")]
    public Task Unlinked(string api, string repository) => PassAsync(api, [], [repository]);

    [Given(@"^aucune autre API$")]
    public static void NoOther()
    {
    }

    [Given(@"^(\S+), sans contrat, proposée par checkout$")]
    public Task WithoutContract(string api)
    {
        catalogued[api] = CatalogueEntry.WithoutContract(Served(api), ApiOwner.Common(),
            new ContractProposal(new Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(DateTimeOffset.UnixEpoch, null)), new ProposedShape([])));
        return PassAsync();
    }

    [When(@"^(\S+) disparaît du catalogue$")]
    public Task Gone(string api)
    {
        catalogued.Remove(api);
        return PassAsync();
    }

    [When(@"^Foundry ne connaît plus l'espace (\S+)$")]
    public void Forgotten(string space) => forgotten.Add(space);

    [Given(@"^(\S+) ouverte à (.+)$")]
    public async Task Open(string api, string company)
    {
        companies.TryAdd(company, PartnerCompany.Named(company));
        await new FilePartnerDecisionJournal(directory).RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(
            new PartnerMove(new PartnerOpening(new ApiName(api), companies[company].Id), PartnerDecisionKind.Opening), new PartnerDecisionTrace(new PartnerDecider("Claire"), clock.Now)), Token);
    }

    [Given(@"^(?:que )?Marc a reçu le droit « Modifier » sur la seule (\S+) dans (\S+)$")]
    public async Task GivenOneApi(string api, string space)
    {
        var rights = new FileApiRightJournal(directory);
        await rights.RecordAsync(new TeamSpaceId(space), new RoleDecisionId(Guid.NewGuid()), (await rights.ReadAsync(new TeamSpaceId(space), Token))
            .Decide(new HeldApi(PersonEmail.Named(AddressOf("Marc"))!, new ApiName(api)), ApiRight.Modify, new RoleTrace("Nadia", clock.Now))!, Token);
    }

    [Given(@"^la revendication d'(\S+) par (\S+) pour (\S+)$")]
    public async Task Claimed(string api, string person, string space)
    {
        await ClaimAsync(IdentityOf(person), api, space);
        Assert.Null(refusal);
    }

    [When(@"^(\S+) revendique (\S+) pour (\S+) le (\S+)$")]
    public Task ClaimOn(string person, string api, string space, string day)
    {
        clock.Now = At(day);
        return Claimed(api, person, space);
    }

    [When(@"^(\S+) tente de revendiquer (\S+) pour (\S+)$")]
    public Task TryToClaim(string person, string api, string space) => ClaimAsync(IdentityOf(person), api, space);

    [When(@"^(\S+) tente de revendiquer (\S+) pour (\S+) ((?:avec|par|pour|sans) .+)$")]
    public Task TryToClaimOtherwise(string person, string api, string space, string way) => ClaimAsync(IdentityBy(person, way), api, space);

    [Given(@"^(?:que )?(\S+) retire la revendication de (?:\S+)$")]
    [When(@"^(\S+) retire la revendication de (?:\S+)$")]
    public async Task Withdraw(string person)
    {
        await TryToWithdraw(person);
        Assert.Null(refusal);
    }

    [When(@"^(\S+) tente de retirer la revendication de (?:\S+)$")]
    public Task TryToWithdraw(string person) => WithdrawAsync(IdentityOf(person));

    [When(@"^(\S+) tente de retirer la revendication de (?:\S+) ((?:avec|par|pour|sans) .+)$")]
    public Task TryToWithdrawOtherwise(string person, string way) => WithdrawAsync(IdentityBy(person, way));

    [Given(@"^(?:que )?Nadia la valide le (\S+)$")]
    [When(@"^Nadia la valide le (\S+)$")]
    public async Task Validate(string day)
    {
        clock.Now = At(day);
        await TryToAnswer("valider");
        Assert.Null(refusal);
    }

    [When(@"^Nadia valide celle de checkout$")]
    public Task ValidateTheLast() => Validate(clock.Now.ToString(Day, CultureInfo.InvariantCulture));

    [Given(@"^(?:que )?Nadia la refuse$")]
    [When(@"^Nadia la refuse$")]
    public async Task Refuse()
    {
        await TryToAnswer("refuser");
        Assert.Null(refusal);
    }

    [When(@"^Nadia tente de la (valider|refuser)$")]
    public Task TryToAnswer(string answer) => AnswerAsync(IdentityOf("Nadia"), answer);

    [When(@"^(\S+) tente de la (valider|refuser) (depuis la page web|par un agent|sans adresse vérifiée)$")]
    public Task TryToAnswerBy(string person, string answer, string way) => AnswerAsync(way switch
    {
        "par un agent" => IdentityBy(person, way),
        "sans adresse vérifiée" => Unverified(IdentityOf(person)),
        _ => IdentityOf(person),
    }, answer);

    [When(@"^Nadia tente de la valider, ayant lu (.+)$")]
    public Task TryToValidateHavingRead(string company) => AnswerAsync(IdentityOf("Nadia"), "valider", companies[company].Id.Value);

    [When(@"^Nadia la valide, ayant lu (.+)$")]
    public async Task ValidateHavingRead(string company)
    {
        await TryToValidateHavingRead(company);
        Assert.Null(refusal);
    }

    [Given(@"^(?:que )?Nadia affecte directement (\S+) à (\S+)$")]
    [When(@"^Nadia affecte directement (\S+) à (\S+)$")]
    public Task Assign(string api, string space) => repositories.Assignments.RecordAsync(new ApiAssignmentDecisionId(Guid.NewGuid()),
        (held, _) => Task.FromResult(held.Assign(new ApiAssignment(new ApiName(api), new TeamSpaceId(space)), [], PartnersRead.None, Trace())), Token);

    [Given(@"^(?:que )?Nadia retire l'affectation d'(\S+)$")]
    [When(@"^Nadia retire l'affectation d'(\S+)$")]
    public Task Unassign(string api) => repositories.Assignments.RecordAsync(new ApiAssignmentDecisionId(Guid.NewGuid()),
        (held, _) => Task.FromResult(held.Withdraw(new ApiName(api), new PartnersOnceWithdrawn([], LoseIt: false), PartnersRead.None, Trace())), Token);

    [Given(@"^(?:que )?Nadia rattache (\S+) à (\S+)$")]
    [When(@"^Nadia rattache (\S+) à (\S+)$")]
    public Task Attach(string repository, string space) => repositories.RecordAsync(new RepositoryDecisionId(Guid.NewGuid()),
        held => held.Attach(Held(repository, space), new ConfirmedSpaces([]), new RepositoryTrace("Nadia", clock.Now)), Token);

    [Given(@"^(?:que )?Nadia détache (\S+) de (\S+)$")]
    [When(@"^Nadia détache (\S+) de (\S+)$")]
    public Task Detach(string repository, string space) => repositories.RecordAsync(new RepositoryDecisionId(Guid.NewGuid()),
        held => held.Detach(Held(repository, space), new RepositoryTrace("Nadia", clock.Now)), Token);

    [Given(@"^pendant que la décision s'enregistre, Nadia rattache (\S+) à (\S+)$")]
    public void AttachedMeanwhile(string repository, string space) => meanwhile = () => Attach(repository, space);

    [Given(@"^pendant que la décision s'enregistre, Nadia rattache puis détache (\S+)$")]
    public void AttachedAndDetachedMeanwhile(string repository) => meanwhile = async () =>
    {
        await Attach(repository, "checkout");
        await Detach(repository, "checkout");
    };

    [Given(@"^pendant que la décision s'enregistre, (\S+) s'ouvre à (.+)$")]
    public void OpenedMeanwhile(string api, string company) => meanwhile = () => Open(api, company);

    [When(@"^Claire tente de lire les revendications de l'instance$")]
    public async Task ClaireLists()
    {
        var caller = IdentityOf("Claire");
        refusal = await Record.ExceptionAsync(async () => await ListAsync(caller));
    }

    [When(@"^Léa tente de lire la revendication d'(\S+) par (\S+)$")]
    public async Task LeaReads(string api, string space) => refusal = await Record.ExceptionAsync(async () => await ReadAsync(IdentityOf("Léa"), api, space));

    [Then(@"^Nadia lit « (api-.+) »$")]
    public async Task NadiaReads(string expected) => Assert.Equal(expected, string.Join(", ", (await ListAsync(IdentityOf("Nadia"))).Claims.Select(one =>
        French.Text("ui.admin.claims.what", one.Api, one.Space) + " · " + French.Text("ui.admin.claims.asked", one.Person, one.At.ToString(Day, CultureInfo.InvariantCulture)))));

    [Then(@"^Nadia ne lit aucune revendication$")]
    public async Task NadiaReadsNone() => Assert.Empty((await ListAsync(IdentityOf("Nadia"))).Claims);

    [Then(@"^Nadia lit que valider ouvre (\S+) à (.+)$")]
    public async Task ReadsThePartners(string api, string company)
    {
        var one = Assert.Single((await ListAsync(IdentityOf("Nadia"))).Claims, listed => listed.Api == api);
        Assert.Equal([new ApiPartnerViewModel(companies[company].Id.Value, company)], one.Partners);
    }

    [Then(@"^(paiements|checkout) lit « (.+) »$")]
    public async Task SpaceReads(string space, string expected)
    {
        var last = (await ReadAsync(IdentityOf(MemberOf(space)), "api-stock", space)).Claim!;
        Assert.Equal(expected, last.Outcome switch
        {
            ApiClaimOutcome.Waiting => French.Text("ui.claim.waiting"),
            ApiClaimOutcome.Refused => French.Text("ui.claim.refused", last.Person),
            ApiClaimOutcome.Validated => French.Text("ui.claim.validated", last.Person),
            ApiClaimOutcome.ClosedAsYours => French.Text("ui.claim.closed.yours", "api-stock"),
            _ => French.Text("ui.claim.closed.elsewhere", "api-stock"),
        });
    }

    [Then(@"^(paiements|checkout) ne lit aucune revendication$")]
    public async Task SpaceReadsNone(string space) => Assert.Null((await ReadAsync(IdentityOf(MemberOf(space)), "api-stock", space)).Claim);

    [Then(@"^(\S+) peut revendiquer (\S+) pour (\S+)$")]
    public async Task May(string person, string api, string space)
    {
        var read = await ReadAsync(IdentityOf(person), api, space);
        Assert.Equal((true, false), (read.Claimable, read.Withdrawable));
    }

    [Then(@"^(\S+) ne peut pas revendiquer (\S+) pour (\S+)$")]
    public Task MayNot(string person, string api, string space) => MayNotAsync(IdentityOf(person), api, space);

    [Then(@"^(\S+) ne peut pas revendiquer (\S+) pour (\S+) (avec un jeton personnel|par un agent|par un pipeline|sans adresse vérifiée)$")]
    public Task MayNotOtherwise(string person, string api, string space, string way) => MayNotAsync(IdentityBy(person, way), api, space);

    // A partner belongs to no team space: they do not even read how a claim stands.
    [Then(@"^(\S+) ne peut pas revendiquer (\S+) pour (\S+) pour une entreprise partenaire$")]
    public Task APartnerReadsNothing(string person, string api, string space) =>
        Assert.ThrowsAsync<NotATeamSpaceMemberException>(() => ReadAsync(IdentityBy(person, "pour une entreprise partenaire"), api, space));

    [Then(@"^Paul ne peut pas revendiquer (\S+) pour (\S+), et peut retirer la revendication$")]
    public async Task MayOnlyWithdraw(string api, string space)
    {
        var read = await ReadAsync(IdentityOf("Paul"), api, space);
        Assert.Equal((false, true, claim!.Value), (read.Claimable, read.Withdrawable, read.Claim!.Id));
    }

    [Then(@"^(\S+) reste sans propriétaire$")]
    public async Task NoOwner(string api) => Assert.True((await OwnerAsync(api)).IsCommon());

    [Then(@"^(\S+) appartient à (\S+)$")]
    public async Task Belongs(string api, string space)
    {
        Assert.Equal(ApiOwner.Of([new TeamSpaceId(space)]), await OwnerAsync(api));
        if (published.Count > 0)
        {
            Assert.Equal(new ApiAssignmentDecided(new ApiName(api), new TeamSpaceId(space), Assigned: true, "Nadia", clock.Now), Assert.Single(published));
        }
    }

    [Then(@"^le journal des affectations affiche « (.+) »$")]
    public async Task JournalShows(string expected)
    {
        var ((step, (api, space)), (person, at)) = Assert.Single((await repositories.Assignments.ReadAsync(Token)).Journal());
        Assert.Equal((expected, ApiAssignmentStep.Assignment), ($"{person} · {at.ToString(Day, CultureInfo.InvariantCulture)} · {api.Value} affectée à {space.Value}", step));
        Assert.Single(published);
    }

    [Then(@"^(?:il|elle) lit « (.+) »$")]
    public void Reads(string expected) => Assert.Equal(expected, refusal switch
    {
        ApiOwnerUnknownException => UnknownOwner,
        ClaimedApiUnknownException unknown => French.Text("ui.refusal." + unknown.Message, unknown.Api.Value),
        ClaimedApiOwnedException owned => French.Text("ui.refusal." + owned.Message, owned.Api.Value),
        AttachedSpaceUnknownException unknown => French.Text("ui.refusal." + unknown.Message, unknown.Space),
        ApiOpenToPartnersException open => French.Text("ui.refusal." + open.Message, string.Join(", ", open.Partners.Select(partner => partner.Name))),
        { } other => French.Text("ui.refusal." + other.Message),
        null => "(aucun refus)",
    });

    [Then(@"^(?:il|elle) lit que cette revendication n'attend plus de réponse$")]
    public void NotWaiting() => Assert.IsType<ApiClaimNotWaitingException>(refusal);

    [Then(@"^il est refusé car il est Lecteur$")]
    public void ReaderRefused() => Assert.IsType<ReaderMayNotChangeException>(refusal);

    [Then(@"^elle est refusée car il faut une personne connectée à la page web$")]
    public void PersonNeeded() => Assert.IsType<ClaimNeedsAPersonException>(refusal);

    [Then(@"^elle est refusée car elle n'administre pas l'instance$")]
    public void NotAnAdministrator() => Assert.IsType<NotAnAdministratorException>(refusal);

    [Then(@"^elle est refusée car elle n'est pas de paiements$")]
    public void NotAMember() => Assert.IsType<NotATeamSpaceMemberException>(refusal);

    Task<Foundry.Domain.TeamContext.ApiClaims> IKeptApiClaimsGateway.ReadAsync(CancellationToken cancellationToken) => journal.ReadAsync(cancellationToken);

    Task IApiClaimJournalGateway.RecordAsync(Func<Foundry.Domain.TeamContext.ApiClaims, CancellationToken, Task<ApiClaimEntry>> decide, CancellationToken cancellationToken) =>
        journal.RecordAsync(decide, cancellationToken);

    /// <summary>The real journal; something else happens after the use case has read the claim, and before the decision is made.</summary>
    async Task IApiClaimJournalGateway.ValidateAsync(
        ApiAssignmentDecisionId id, Func<Foundry.Domain.TeamContext.ApiClaims, CancellationToken, Task<ApiClaimAnswer>> decide, CancellationToken cancellationToken)
    {
        await meanwhile();
        await journal.ValidateAsync(id, decide, cancellationToken);
    }

    Task IDomainEventPublisher.PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
    {
        published.Add(Assert.IsType<ApiAssignmentDecided>(domainEvent));
        return Task.CompletedTask;
    }

    Task<PartnerCompanies> IPartnerCompaniesGateway.ReadAsync(CancellationToken cancellationToken) => new PartnersOf([.. companies.Values]).ReadAsync(cancellationToken);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DateTimeOffset At(string day) => DateTimeOffset.Parse(day + "T09:00:00Z", CultureInfo.InvariantCulture);

    private static string MemberOf(string space) => space == "paiements" ? "Claire" : "Léa";

    private static string AddressOf(string person) => person.ToLowerInvariant().Replace('é', 'e') + "@acme.example";

    private static ServedApi Served(string api) => new(ApiIdentity.Of(api, "1.4.0"), ApiProtocol.Rest);

    private static SpaceRepository Held(string repository, string space) => new TypedRepository(space, "github", repository).Read();

    private ApiAssignmentTrace Trace() => new("Nadia", clock.Now);

    private Task GiveAsync(string person, string space, SpaceRole role) => GiveAsync(PersonEmail.Named(AddressOf(person))!, space, role);

    private Task GiveAsync(RoleHolder holder, string space, SpaceRole role) => new FileRoleJournal(directory).RecordAsync(new TeamSpaceId(space), new RoleDecisionId(Guid.NewGuid()),
        new RoleDecision(new RoleChange(holder, new RoleReplacement(null, role)), new RoleTrace("Nadia", clock.Now)), Token);

    /// <summary>The identity of the person as their provider writes it; Nadia administers the instance.</summary>
    private static ClaimsPrincipal IdentityOf(string person, params Claim[] more) => new(new ClaimsIdentity(
        [
            new("iss", "https://id.acme.example"), new("sub", person), new("preferred_username", person),
            new(ClaimsUserAuthorization.EmailClaim, AddressOf(person)), new(ClaimsUserAuthorization.EmailVerifiedClaim, "true"),
            .. person == "Nadia" ? [new Claim(ClaimsUserAuthorization.GroupsClaim, Administrators)] : Array.Empty<Claim>(), .. more,
        ], "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    /// <summary>The same person, whose provider does not say it verified their address.</summary>
    private static ClaimsPrincipal Unverified(ClaimsPrincipal person)
    {
        var identity = (ClaimsIdentity)person.Identity!;
        identity.RemoveClaim(identity.FindFirst(ClaimsUserAuthorization.EmailVerifiedClaim));
        return person;
    }

    /// <summary>The same rights through something else than the person signed in to the web page.</summary>
    private static ClaimsPrincipal IdentityBy(string person, string way)
    {
        var space = person == "Léa" ? "checkout" : "paiements";
        return way switch
        {
            "avec un jeton personnel" => PersonalTokenIdentity.Of(new TokenBearer(
                new IdentifiedPerson(new PersonId("https://id.acme.example", person), new PersonStanding(person, [PersonEmail.Named(AddressOf(person))!])),
                new TokenScope(new TeamSpaceId(space), TokenAbility.Proposal)), "preferred_username"),
            "par un agent" => IdentityOf(person, new Claim(ClaimsUserAuthorization.ConsentClaim, space)),
            "pour une entreprise partenaire" => IdentityOf(person, new Claim(ClaimsUserAuthorization.PartnerClaim, "partner:lumen-bank")),
            // A service account of the group of the space, and a person whose provider says nothing of their address: a name, a date, a group.
            _ => new(new ClaimsIdentity([new("iss", "https://id.acme.example"), new("sub", way), new("preferred_username", way), new(ClaimsUserAuthorization.GroupsClaim, "GRP-" + space),
                .. way == "sans adresse vérifiée" ? [new Claim(ClaimsUserAuthorization.EmailClaim, AddressOf(person))] : Array.Empty<Claim>()], "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim)),
        };
    }

    private async Task<ClaimsUserAuthorization> RightsOfAsync(ClaimsPrincipal person)
    {
        var given = InstanceRights.Of(await new FileRoleJournal(directory).ReadAllAsync(Token), await new FileApiRightJournal(directory).ReadAllAsync(Token));
        return new ClaimsUserAuthorization(() => person, Administrators, () => PartnerCompanies.None, () => given);
    }

    private ApiClaimSources Sources(ClaimsPrincipal person, IUserAuthorization rights) => new(new PersonAtTheWebPage(new PersonSignedIn(() => person, () => clock.Now, rights, clock)),
        new Known(forgotten), new CatalogueApiProvenances(Catalogue()), new CatalogueAssignableApis(Catalogue(), new FilePartnerDecisionJournal(directory), this));

    private async Task ClaimAsync(ClaimsPrincipal person, string api, string space)
    {
        var (id, rights) = (new ApiClaimId(Guid.NewGuid()), await RightsOfAsync(person));
        refusal = await Record.ExceptionAsync(() => new ClaimApiUseCase(this, Sources(person, rights), clock, rights)
            .HandleAsync(new ClaimApiCommand(id, new TeamSpaceId(space), new ApiName(api)), Token));
        claim = refusal is null ? id : claim;
    }

    private async Task WithdrawAsync(ClaimsPrincipal person)
    {
        var rights = await RightsOfAsync(person);
        refusal = await Record.ExceptionAsync(() => new WithdrawApiClaimUseCase(this, Sources(person, rights), clock, rights).HandleAsync(new WithdrawApiClaimCommand(claim!), Token));
    }

    private async Task AnswerAsync(ClaimsPrincipal person, string answer, params string[] read)
    {
        var rights = await RightsOfAsync(person);
        var sources = Sources(person, rights);
        refusal = await Record.ExceptionAsync(() => answer == "refuser"
            ? new RefuseApiClaimUseCase(this, sources, clock, rights).HandleAsync(new RefuseApiClaimCommand(claim!), Token)
            : new ValidateApiClaimUseCase(this, sources, clock, rights, this).HandleAsync(new ValidateApiClaimCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), claim!, new PartnersRead(read)), Token));
    }

    private async Task<ApiClaimsViewModel> ListAsync(ClaimsPrincipal person)
    {
        var rights = await RightsOfAsync(person);
        return await new ListApiClaimsUseCase(this, Sources(person, rights), rights).HandleAsync(new ListApiClaimsQuery(), Token);
    }

    private async Task<ApiClaimViewModel> ReadAsync(ClaimsPrincipal person, string api, string space)
    {
        var rights = await RightsOfAsync(person);
        return await new RetrieveApiClaimUseCase(this, Sources(person, rights), rights).HandleAsync(new RetrieveApiClaimQuery(new TeamSpaceId(space), new ApiName(api)), Token);
    }

    private async Task MayNotAsync(ClaimsPrincipal person, string api, string space)
    {
        var read = await ReadAsync(person, api, space);
        Assert.Equal((false, false), (read.Claimable, read.Withdrawable));
    }

    private VisibleKeptCatalogue Catalogue() => new(
        new CatalogueOwnedNow(new FileCatalogueStore(directory), new TeamSpaceRepositoryOwners(repositories)), new FileVisibilityJournal(directory));

    private async Task<ApiOwner> OwnerAsync(string api) => (await Catalogue().ReadAsync(Token))!.Entries.Named(new ApiName(api))!.Import.Owner;

    private Task PassAsync(string api, string[] read, string[] unlinked)
    {
        catalogued[api] = new CatalogueEntry(Served(api), new ApiImport(ApiOwner.Common(), new ImportOrigin(new ImportDate(clock.Now), new ImportRepositories(null, new ImportingRepositories(
            [.. read.Select(name => new RepositoryName(Forge.GitHub, name))], [.. unlinked.Select(name => new RepositoryName(Forge.GitHub, name))])))));
        return PassAsync();
    }

    private Task PassAsync() => new FileCatalogueStore(directory).WriteAsync(InternalCatalogue.Of([.. catalogued.Values], clock.Now), Token);

    /// <summary>The spaces of the scenario, but those Foundry forgot.</summary>
    private sealed class Known(HashSet<string> forgotten) : IKnownTeamSpaces
    {
        public Task<bool> KnowsAsync(TeamSpaceId space, CancellationToken cancellationToken) => Task.FromResult(!forgotten.Contains(space.Value));
    }
}
