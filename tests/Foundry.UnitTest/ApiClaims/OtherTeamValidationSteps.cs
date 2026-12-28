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

// Bindings of other-team-validation.feature (A4.6, A4.7, A4.8): the claims, the option, the assignments and the catalogue are kept in the real
// files; each person is read from the claims of their identity, with the roles in force when they ask, as a request does.
namespace Foundry.UnitTest.ApiClaims;

[Binding]
[Scope(Tag = "other-team-validation")]
public sealed class OtherTeamValidationSteps : IDisposable, IDomainEventPublisher, IPartnerCompaniesGateway, IApiClaimJournalGateway, IDeletedApis, IKnownTeamSpaces
{
    private const string Day = "yyyy-MM-dd";
    private const string Administrators = "foundry-admins";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-other-team-").FullName;
    private readonly PassTime clock = new() { Now = At("2027-01-12") };
    private readonly RepositoryJournal repositories;
    private readonly ClaimsWithoutDeletedApis journal;
    private readonly OtherTeamValidationJournal option;
    private readonly Dictionary<string, CatalogueEntry> catalogued = [];
    private readonly Dictionary<string, PartnerCompany> companies = [];
    private readonly Dictionary<string, SpaceRole> roles = [];
    private readonly Dictionary<string, ApiClaimId> claimed = [];
    private readonly List<(string Person, string Group)> groups = [];
    private readonly List<string> told = [];
    private readonly List<ApiAssignmentDecided> published = [];
    private readonly HashSet<ApiName> deleted = [];
    private readonly HashSet<string> forgotten = [];
    private Func<Task> meanwhile = () => Task.CompletedTask;
    private ApiClaimId? claim;
    private Exception? refusal;

    public OtherTeamValidationSteps()
    {
        repositories = new RepositoryJournal(new FileRepositoryLines(directory), ConfiguredTeamBindings.Of("livraison=acme/livraison-api", null), Assert.Fail);
        journal = new ClaimsWithoutDeletedApis(new ApiClaimJournal(new FileApiClaimLines(directory, new FileAssignmentLines(directory)), repositories, Assert.Fail), this);
        option = new OtherTeamValidationJournal(new FileOtherTeamValidationLines(directory), told.Add);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^(?:que )?Claire est Contributrice de paiements, Léa Contributrice de checkout, Paul Administrateur de livraison, Marc Lecteur de checkout$")]
    public async Task People()
    {
        await GiveAsync("Claire", "paiements", SpaceRole.Contributor);
        await GiveAsync("Léa", "checkout", SpaceRole.Contributor);
        await GiveAsync("Paul", "livraison", SpaceRole.Administrator);
        await GiveAsync("Marc", "checkout", SpaceRole.Reader);
        await GiveAsync(GroupName.Named("GRP-checkout")!, "checkout", SpaceRole.Contributor);
        await GiveAsync(GroupName.Named("GRP-lecteurs")!, "paiements", SpaceRole.Reader);
        await GiveAsync(GroupName.Named("GRP-paiements")!, "paiements", SpaceRole.Contributor);
    }

    [Given(@"^(?:que )?Karim est Contributeur de checkout et de paiements$")]
    public async Task Karim()
    {
        await GiveAsync("Karim", "checkout", SpaceRole.Contributor);
        await GiveAsync("Karim", "paiements", SpaceRole.Contributor);
    }

    [Given(@"^(?:que )?Léa devient Lectrice de paiements$")]
    public Task BecomesAReader() => GiveAsync("Léa", "paiements", SpaceRole.Reader);

    [Given(@"^(?:que )?Léa entre dans un groupe (Lecteur|Contributeur) de paiements$")]
    public void EntersAGroup(string role) => groups.Add(("Léa", role == "Lecteur" ? "GRP-lecteurs" : "GRP-paiements"));

    [Given(@"^(?:que )?(\S+) porte le groupe (\S+)$")]
    public void Carries(string person, string group) => groups.Add((person, group));

    [Given(@"^un réglage qui rattache un dépôt à livraison$")]
    [Given(@"^des rôles donnés dans checkout$")]
    public static void KnownAlready()
    {
        // The settings of the constructor, and the roles of the background.
    }

    [Given(@"^l'espace (\S+) créé par Nadia$")]
    public Task Created(string space) => new FileSpaceJournal(directory).RecordAsync(new RoleDecisionId(Guid.NewGuid()),
        new SpaceDecision(new SpaceChange(SpaceStep.Creation, new NamedSpace(new TeamSpaceId(space), SpaceName.Named("Équipe " + space)!)), new RoleTrace("Nadia", clock.Now)), Token);

    [Given(@"^(\S+) affectée à (\S+) par Nadia$")]
    public Task Assigned(string api, string space) => repositories.Assignments.RecordAsync(new ApiAssignmentDecisionId(Guid.NewGuid()),
        (held, _) => Task.FromResult(held.Assign(new ApiAssignment(new ApiName(api), new TeamSpaceId(space)), [], PartnersRead.None, new ApiAssignmentTrace("Nadia", clock.Now))), Token);

    [Given(@"^(?:que )?Karim quitte paiements$")]
    public Task Leaves() => GiveAsync("Karim", "paiements", null);

    [Given(@"^(?:que )?Marc a reçu le droit « Modifier » sur la seule (\S+) dans (\S+)$")]
    public async Task GivenOneApi(string api, string space)
    {
        var rights = new FileApiRightJournal(directory);
        await rights.RecordAsync(new TeamSpaceId(space), new RoleDecisionId(Guid.NewGuid()), (await rights.ReadAsync(new TeamSpaceId(space), Token))
            .Decide(new HeldApi(PersonEmail.Named(AddressOf("Marc"))!, new ApiName(api)), ApiRight.Modify, new RoleTrace("Nadia", clock.Now))!, Token);
    }

    [Given(@"^(\S+) sans propriétaire$")]
    public Task Ownerless(string api) => PassAsync(api, ["acme/" + api], []);

    [Given(@"^(\S+) ouverte aux personnes non connectées$")]
    public Task OpenToAll(string api) => ShowAsync(api, ApiVisibility.Public);

    [Given(@"^(\S+) ouverte à (.+)$")]
    public async Task Open(string api, string company)
    {
        companies.TryAdd(company, PartnerCompany.Named(company));
        await new FilePartnerDecisionJournal(directory).RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(
            new PartnerMove(new PartnerOpening(new ApiName(api), companies[company].Id), PartnerDecisionKind.Opening), new PartnerDecisionTrace(new PartnerDecider("Claire"), clock.Now)), Token);
    }

    [Given(@"^la revendication d'(\S+) par (\S+) pour (\S+)$")]
    public async Task Claimed(string api, string person, string space)
    {
        var (id, caller) = (new ApiClaimId(Guid.NewGuid()), IdentityOf(person));
        var rights = await RightsOfAsync(caller);
        await new ClaimApiUseCase(journal, Sources(caller, rights), clock, rights).HandleAsync(new ClaimApiCommand(id, new TeamSpaceId(space), new ApiName(api)), Token);
        claimed[space] = id;
        claim = id;
    }

    [Given(@"^(?:que )?Nadia la refuse$")]
    public async Task Refused()
    {
        await TryToRefuse("Nadia");
        Assert.Null(refusal);
    }

    [Given(@"^pendant que la validation s'enregistre, (.+)$")]
    public void Meanwhile(string happening) => meanwhile = happening switch
    {
        "livraison revendique api-stock" => () => Claimed("api-stock", "Paul", "livraison"),
        "Nadia désactive l'option" => () => Decide("désactive", "2027-01-13"),
        "api-stock s'ouvre à Lumen Bank" => () => Open("api-stock", "Lumen Bank"),
        "api-stock s'ouvre à tous" => () => OpenToAll("api-stock"),
        "Léa entre dans paiements" => BecomesAReader,
        "Léa perd son rôle dans checkout" => () => GiveAsync("Léa", "checkout", null),
        "Claire retire la revendication" => WithdrawnByClaireAsync,
        _ => throw new ArgumentOutOfRangeException(nameof(happening), happening, "unknown"),
    };

    private async Task WithdrawnByClaireAsync()
    {
        var caller = IdentityOf("Claire");
        var rights = await RightsOfAsync(caller);
        await new WithdrawApiClaimUseCase(journal, Sources(caller, rights), clock, rights).HandleAsync(new WithdrawApiClaimCommand(claimed["paiements"]), Token);
    }

    [When(@"^(\S+) la valide le (\S+)$")]
    public async Task Validates(string person, string day)
    {
        clock.Now = At(day);
        await TryToValidate(person);
        Assert.Null(refusal);
    }

    [When(@"^Nadia la valide$")]
    public async Task NadiaValidates()
    {
        var caller = IdentityOf("Nadia");
        var rights = await RightsOfAsync(caller);
        await new ValidateApiClaimUseCase(journal, Sources(caller, rights), clock, rights, this)
            .HandleAsync(new ValidateApiClaimCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), claim!, PartnersRead.None), Token);
    }

    [When(@"^(\S+) tente de la valider$")]
    public Task TryToValidate(string person) => ValidateAsync(IdentityOf(person));

    [When(@"^Léa tente de la valider ((?:avec|par|pour|sans) .+)$")]
    public Task TryToValidateOtherwise(string way) => ValidateAsync(LeaBy(way));

    [When(@"^Léa tente de valider celle de (\S+)$")]
    public Task TryToValidateThatOf(string space)
    {
        claim = claimed[space];
        return TryToValidate("Léa");
    }

    [When(@"^(\S+) tente de la refuser$")]
    public async Task TryToRefuse(string person)
    {
        var caller = IdentityOf(person);
        var rights = await RightsOfAsync(caller);
        refusal = await Record.ExceptionAsync(() => new RefuseApiClaimUseCase(journal, Sources(caller, rights), clock, rights).HandleAsync(new RefuseApiClaimCommand(claim!), Token));
    }

    [Given(@"^(?:que )?Nadia (désactive|active) l'option le (\S+)$")]
    [When(@"^Nadia (désactive|active) l'option le (\S+)$")]
    public async Task Decide(string step, string day)
    {
        clock.Now = At(day);
        await DecideAsync(IdentityOf("Nadia"), step == "active");
        Assert.Null(refusal);
    }

    [When(@"^Nadia ne change rien à l'option$")]
    public async Task DecidesNothing()
    {
        await DecideAsync(IdentityOf("Nadia"), null);
        Assert.Null(refusal);
    }

    [When(@"^(\S+) tente de désactiver l'option (depuis la page web|par un agent|sans adresse vérifiée)$")]
    public Task TryToDisable(string person, string way) => DecideAsync(way switch
    {
        "par un agent" => IdentityOf(person, new Claim(ClaimsUserAuthorization.ConsentClaim, "checkout")),
        "sans adresse vérifiée" => Unverified(IdentityOf(person)),
        _ => IdentityOf(person),
    }, false);

    [When(@"^Léa tente de lire l'option$")]
    public async Task TryToRead()
    {
        var rights = await RightsOfAsync(IdentityOf("Léa"));
        refusal = await Record.ExceptionAsync(() => new ReadOtherTeamValidationUseCase(option, rights).HandleAsync(Token));
    }

    [When(@"^(\S+) (devient privée|est supprimée du catalogue de Foundry|disparaît du catalogue|perd le lien à son dépôt)$")]
    public Task Becomes(string api, string what)
    {
        switch (what)
        {
            case "devient privée":
                return ShowAsync(api, ApiVisibility.Private);
            case "est supprimée du catalogue de Foundry":
                deleted.Add(new ApiName(api));
                return Task.CompletedTask;
            case "disparaît du catalogue":
                catalogued.Remove(api);
                return PassAsync();
            default:
                return PassAsync(api, [], ["acme/livraison-api"]);
        }
    }

    [When(@"^Foundry ne connaît plus l'espace (\S+)$")]
    public void Forgotten(string space) => forgotten.Add(space);

    [When(@"^le journal de l'option est abîmé$")]
    public Task Damaged() => File.AppendAllTextAsync(Path.Combine(directory, ".access", "other-team-validation.jsonl"), "{ torn }\n", Token);

    [When(@"^la dernière ligne du journal de l'option est coupée$")]
    public async Task CutShort()
    {
        var file = Path.Combine(directory, ".access", "other-team-validation.jsonl");
        await File.WriteAllTextAsync(file, (await File.ReadAllTextAsync(file, Token))[..^3], Token);
    }

    [Then(@"^(\S+) lit à valider « (.+) »$")]
    public async Task ReadsToValidate(string person, string expected) => Assert.Equal(expected, string.Join(", ", (await ListAsync(IdentityOf(person))).Claims.Select(one =>
        $"{one.Api} · {one.Space} · {one.At.ToString(Day, CultureInfo.InvariantCulture)}{(one.Obstacle is null ? string.Empty : " : " + French.Text("ui.refusal." + one.Obstacle))}")));

    [Then(@"^(\S+) ne lit rien à valider$")]
    public async Task ReadsNothing(string person) => Assert.Empty((await ListAsync(IdentityOf(person))).Claims);

    [Then(@"^Léa ne lit rien à valider ((?:avec|par|pour|sans) .+)$")]
    public async Task ReadsNothingOtherwise(string way) => Assert.Empty((await ListAsync(LeaBy(way))).Claims);

    [Then(@"^Léa ne peut pas lire ce qui est à valider$")]
    public async Task CannotRead()
    {
        await Assert.ThrowsAsync<OtherTeamValidationUnreadableException>(() => ListAsync(IdentityOf("Léa")));
        Assert.StartsWith("Only the administrators of the instance validate the claims on the APIs while ", Assert.Single(told), StringComparison.Ordinal);
    }

    [Then(@"^Nadia ne lit aucune revendication$")]
    public async Task NadiaReadsNone() => Assert.Empty((await AdministratorListAsync()).Claims);

    [Then(@"^Nadia lit la revendication de paiements$")]
    public async Task NadiaReadsIt() => Assert.Equal("paiements", Assert.Single((await AdministratorListAsync()).Claims).Space);

    [Then(@"^(?:il|elle) lit « (.+) »$")]
    public void Reads(string expected) => Assert.Equal(expected, refusal switch
    {
        AttachedSpaceUnknownException unknown => French.Text("ui.refusal." + unknown.Message, unknown.Space),
        { } other => French.Text("ui.refusal." + other.Message),
        null => "(aucun refus)",
    });

    [Then(@"^le changement est refusé car il faut administrer l'instance$")]
    public void AdministratorNeeded() => Assert.IsType<NotAnAdministratorException>(refusal);

    [Then(@"^le changement est refusé car il faut une personne connectée à la page web$")]
    public void PersonNeeded() => Assert.IsType<ClaimNeedsAPersonException>(refusal);

    [Then(@"^(\S+) reste sans propriétaire$")]
    public async Task NoOwner(string api)
    {
        Assert.True((await OwnerAsync(api)).IsCommon());
        Assert.Empty(published);
    }

    [Then(@"^(\S+) appartient à (\S+)$")]
    public async Task Belongs(string api, string space) => Assert.Equal(ApiOwner.Of([new TeamSpaceId(space)]), await OwnerAsync(api));

    [Then(@"^paiements lit « (.+) »$")]
    public async Task SpaceReads(string expected)
    {
        var caller = IdentityOf("Claire");
        var rights = await RightsOfAsync(caller);
        var read = await new RetrieveApiClaimUseCase(journal, Sources(caller, rights), rights).HandleAsync(new RetrieveApiClaimQuery(new TeamSpaceId("paiements"), new ApiName("api-stock")), Token);
        Assert.Equal((ApiClaimOutcome.Validated, expected), (read.Claim!.Outcome, French.Text("ui.claim.validated", read.Claim.Person)));
    }

    [Then(@"^le journal des affectations affiche « (.+) »$")]
    public async Task JournalShows(string expected)
    {
        var ((step, (api, space)), (person, at)) = Assert.Single((await repositories.Assignments.ReadAsync(Token)).Journal());
        Assert.Equal((expected, ApiAssignmentStep.Assignment), ($"{person} · {at.ToString(Day, CultureInfo.InvariantCulture)} · {api.Value} affectée à {space.Value}", step));
    }

    [Then(@"^l'affectation est annoncée comme une affectation directe$")]
    public void Announced() => Assert.Equal([new ApiAssignmentDecided(new ApiName("api-stock"), new TeamSpaceId("paiements"), Assigned: true, "Léa", clock.Now)], published);

    [Then(@"^le journal de l'option affiche « (.+) »$")]
    public async Task OptionJournalShows(string expected) => Assert.Equal(expected, string.Join(", ", (await OptionAsync()).Decisions.Select(one =>
        $"{one.Person} · {one.At.ToString(Day, CultureInfo.InvariantCulture)} · {(one.Active ? "activée" : "désactivée")}")));

    [Then(@"^l'option est active, sans aucune décision$")]
    public async Task ActiveByDefault()
    {
        var held = await OptionAsync();
        Assert.True(held.Active);
        Assert.Empty(held.Decisions);
    }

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

    Task<IReadOnlySet<ApiName>> IDeletedApis.DeletedAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlySet<ApiName>>(deleted);

    Task<bool> IKnownTeamSpaces.KnowsAsync(TeamSpaceId space, CancellationToken cancellationToken) => Task.FromResult(!forgotten.Contains(space.Value));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DateTimeOffset At(string day) => DateTimeOffset.Parse(day + "T09:00:00Z", CultureInfo.InvariantCulture);

    private static string AddressOf(string person) => person.ToLowerInvariant().Replace('é', 'e') + "@acme.example";

    private Task ShowAsync(string api, ApiVisibility visibility) => new FileVisibilityJournal(directory).RecordAsync(new ApiName(api), new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Paul", new TeamSpaceId("livraison")), clock.Now)), Token);

    /// <summary>The role of this person in this space, in place of the one they had; none takes it from them.</summary>
    private async Task GiveAsync(string person, string space, SpaceRole? role)
    {
        SpaceRole? before = roles.TryGetValue(person + space, out var held) ? held : null;
        await new FileRoleJournal(directory).RecordAsync(new TeamSpaceId(space), new RoleDecisionId(Guid.NewGuid()),
            new RoleDecision(new RoleChange(PersonEmail.Named(AddressOf(person))!, new RoleReplacement(before, role)), new RoleTrace("Nadia", clock.Now)), Token);
        roles[person + space] = role ?? default;
    }

    private Task GiveAsync(GroupName group, string space, SpaceRole role) => new FileRoleJournal(directory).RecordAsync(new TeamSpaceId(space), new RoleDecisionId(Guid.NewGuid()),
        new RoleDecision(new RoleChange(group, new RoleReplacement(null, role)), new RoleTrace("Nadia", clock.Now)), Token);

    /// <summary>The identity of the person as their provider writes it, with the groups they entered; Nadia administers the instance.</summary>
    private ClaimsPrincipal IdentityOf(string person, params Claim[] more) => new(new ClaimsIdentity(
        [
            new("iss", "https://id.acme.example"), new("sub", person), new("preferred_username", person),
            new(ClaimsUserAuthorization.EmailClaim, AddressOf(person)), new(ClaimsUserAuthorization.EmailVerifiedClaim, "true"),
            .. person == "Nadia" ? [new Claim(ClaimsUserAuthorization.GroupsClaim, Administrators)] : Array.Empty<Claim>(),
            .. groups.Where(held => held.Person == person).Select(held => new Claim(ClaimsUserAuthorization.GroupsClaim, held.Group)), .. more,
        ], "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    /// <summary>The same person, whose provider does not say it verified their address.</summary>
    private static ClaimsPrincipal Unverified(ClaimsPrincipal person)
    {
        var identity = (ClaimsIdentity)person.Identity!;
        identity.RemoveClaim(identity.FindFirst(ClaimsUserAuthorization.EmailVerifiedClaim));
        return person;
    }

    /// <summary>The rights of Léa through something else than herself signed in to the web page.</summary>
    private ClaimsPrincipal LeaBy(string way) => way switch
    {
        "avec un jeton personnel" => PersonalTokenIdentity.Of(new TokenBearer(
            new IdentifiedPerson(new PersonId("https://id.acme.example", "Léa"), new PersonStanding("Léa", [PersonEmail.Named(AddressOf("Léa"))!])),
            new TokenScope(new TeamSpaceId("checkout"), TokenAbility.Proposal)), "preferred_username"),
        "par un agent" => IdentityOf("Léa", new Claim(ClaimsUserAuthorization.ConsentClaim, "checkout")),
        "pour une entreprise partenaire" => IdentityOf("Léa", new Claim(ClaimsUserAuthorization.PartnerClaim, "partner:lumen-bank")),
        _ => new(new ClaimsIdentity([new("iss", "https://id.acme.example"), new("sub", way), new("preferred_username", way), new(ClaimsUserAuthorization.GroupsClaim, "GRP-checkout"),
            .. way == "sans adresse vérifiée" ? [new Claim(ClaimsUserAuthorization.EmailClaim, AddressOf("Léa"))] : Array.Empty<Claim>()], "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim)),
    };

    private async Task<ClaimsUserAuthorization> RightsOfAsync(ClaimsPrincipal person)
    {
        var given = InstanceRights.Of(await new FileRoleJournal(directory).ReadAllAsync(Token), await new FileApiRightJournal(directory).ReadAllAsync(Token));
        return new ClaimsUserAuthorization(() => person, Administrators, () => PartnerCompanies.None, () => given);
    }

    private OtherTeamClaimSources Sources(ClaimsPrincipal person, IUserAuthorization rights) => new(
        new ApiClaimSources(PageOf(person, rights), this, new CatalogueApiProvenances(Catalogue()), new CatalogueAssignableApis(Catalogue(), new FilePartnerDecisionJournal(directory), this)), option,
        new RecognisedSpaces(new FileSpaceJournal(directory), new FileRoleJournal(directory)), repositories,
        new RightsReadAgain(new FileRoleJournal(directory), new FileApiRightJournal(directory),
            new SpaceArchiveJournal(new FileSpaceArchiveLines(directory, new FileAssignmentLines(directory)), Assert.Fail), now => new ClaimsUserAuthorization(() => person, Administrators, () => PartnerCompanies.None, () => now)),
        new CatalogueReadersOnceOwned(new FilePartnerDecisionJournal(directory), this, new FileVisibilityJournal(directory)));

    private PersonAtTheWebPage PageOf(ClaimsPrincipal person, IUserAuthorization rights) => new(new PersonSignedIn(() => person, () => clock.Now, rights, clock));

    private async Task ValidateAsync(ClaimsPrincipal person)
    {
        var rights = await RightsOfAsync(person);
        refusal = await Record.ExceptionAsync(() => new ValidateOtherTeamClaimUseCase(this, Sources(person, rights), clock, rights, this)
            .HandleAsync(new ValidateOtherTeamClaimCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), claim!), Token));
    }

    private async Task DecideAsync(ClaimsPrincipal person, bool? active)
    {
        var rights = await RightsOfAsync(person);
        refusal = await Record.ExceptionAsync(() => new DecideOtherTeamValidationUseCase(option, PageOf(person, rights), clock, rights)
            .HandleAsync(new DecideOtherTeamValidationCommand(new OtherTeamValidationDecisionId(Guid.NewGuid()), active, null), Token));
    }

    private async Task<OtherTeamClaimsViewModel> ListAsync(ClaimsPrincipal person)
    {
        var rights = await RightsOfAsync(person);
        return await new ListOtherTeamClaimsUseCase(journal, Sources(person, rights), rights).HandleAsync(new ListOtherTeamClaimsQuery(), Token);
    }

    private async Task<ApiClaimsViewModel> AdministratorListAsync()
    {
        var nadia = IdentityOf("Nadia");
        var rights = await RightsOfAsync(nadia);
        return await new ListApiClaimsUseCase(journal, Sources(nadia, rights), rights).HandleAsync(new ListApiClaimsQuery(), Token);
    }

    private async Task<OtherTeamValidationViewModel> OptionAsync() => await new ReadOtherTeamValidationUseCase(option, await RightsOfAsync(IdentityOf("Nadia"))).HandleAsync(Token);

    private VisibleKeptCatalogue Catalogue() => new(
        new CatalogueOwnedNow(new FileCatalogueStore(directory), new TeamSpaceRepositoryOwners(repositories)), new FileVisibilityJournal(directory));

    private async Task<ApiOwner> OwnerAsync(string api) => (await Catalogue().ReadAsync(Token))!.Entries.Named(new ApiName(api))!.Import.Owner;

    private Task PassAsync(string api, string[] read, string[] unlinked)
    {
        catalogued[api] = new CatalogueEntry(new ServedApi(ApiIdentity.Of(api, "1.4.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportOrigin(new ImportDate(clock.Now),
            new ImportRepositories(null, new ImportingRepositories([.. read.Select(name => new RepositoryName(Forge.GitHub, name))], [.. unlinked.Select(name => new RepositoryName(Forge.GitHub, name))])))));
        return PassAsync();
    }

    private Task PassAsync() => new FileCatalogueStore(directory).WriteAsync(InternalCatalogue.Of([.. catalogued.Values], clock.Now), Token);
}
