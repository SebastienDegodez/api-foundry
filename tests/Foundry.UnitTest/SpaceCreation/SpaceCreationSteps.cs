using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Reqnroll;

// Bindings of space-creation.feature (A2.2, A2.3): Nadia administers the instance and creates, renames and lists the team spaces
// through the use cases of the Administration, kept in the real file journals; each person is read from the groups of their
// identity with the roles in force when they ask, as a request does. The spaces nobody created come from the real sources.
namespace Foundry.UnitTest.SpaceCreation;

[Binding]
[Scope(Tag = "space-creation")]
public sealed class SpaceCreationSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string AdministratorsGroup = "foundry-admins";

    private static readonly ApiName AcmeApi = new("acme-payments");
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-space-creation-").FullName;
    private readonly PassTime clock = new();
    private readonly InMemoryProposalStore proposals = new();
    private readonly FileSpaceJournal journal;
    private readonly FileRoleJournal roles;
    private readonly FileApiRightJournal rights;
    private readonly List<string> groupsOfNadia = [AdministratorsGroup];
    private string? bindings;
    private ClaimsUserAuthorization? person;
    private MyTeamSpacesViewModel? mine;
    private TeamSpacesViewModel? listed;
    private Exception? refusal;

    public SpaceCreationSteps()
    {
        journal = new FileSpaceJournal(directory);
        roles = new FileRoleJournal(directory);
        rights = new FileApiRightJournal(directory);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^(?:que )?Nadia a créé l'espace (\S+), affiché « (.+) », le (\S+)$")]
    public async Task Created(string space, string name, string day)
    {
        await Create(space, name, day);
        Assert.Null(refusal);
    }

    [When(@"^Nadia tente de créer l'espace (.+), affiché « (.+) », le (\S+)$")]
    public async Task Create(string space, string name, string day)
    {
        At(day);
        await TryAsync(await NadiaAsync(), user => CreateAsync(user, space, name, "Nadia"));
    }

    [When(@"^Nadia (?:renomme|tente de renommer) (\S+) en « (.+) » le (\S+)$")]
    public async Task Rename(string space, string name, string day)
    {
        At(day);
        await TryAsync(await NadiaAsync(), user => RenameAsync(user, space, name, "Nadia"));
    }

    [When(@"^Karim, du groupe checkout, tente de créer l'espace (.+), affiché « (.+) »$")]
    public async Task KarimCreates(string space, string name) => await TryAsync(await SignInAsync("checkout"), user => CreateAsync(user, space, name, "Karim"));

    [When(@"^Karim, du groupe checkout, tente de renommer (\S+) en « (.+) »$")]
    public async Task KarimRenames(string space, string name) => await TryAsync(await SignInAsync("checkout"), user => RenameAsync(user, space, name, "Karim"));

    [Given(@"^(?:que )?Nadia a nommé le groupe (\S+) Contributeur de (\S+)$")]
    public Task Named(string group, string space) => new DecideSpaceRoleUseCase(roles, clock, SignedInUser.Administrator()).HandleAsync(
        new DecideSpaceRoleCommand(new RoleDecisionId(Guid.NewGuid()), new TeamSpaceId(space), new RoleChoice(GroupName.Named(group)!, SpaceRole.Contributor), "Nadia"), Token);

    [Given(@"^api-paiement, API de (\S+)$")]
    public void Owned(string space) => bindings = $"{space}=acme/api-paiement";

    [Given(@"^(?:que )?personne n'a rien décidé sur l'espace checkout$")]
    public async Task Undecided() => Assert.Empty((await roles.ReadAllAsync(Token)).DecidedSpaces);

    [Given(@"^l'espace checkout, né (?:de |d'|des |du )(.+)$")]
    public async Task Born(string origin)
    {
        var checkout = new TeamSpaceId("checkout");
        switch (origin)
        {
            case "un rôle donné à un groupe":
                await Named("GRP-SEC-CHK-0007", "checkout");
                break;
            case "un droit donné sur une API":
                var given = new ApiRightChange(new HeldApi(GroupName.Named("GRP-SEC-CHK-0007")!, AcmeApi), new ApiRightReplacement(null, ApiRight.Manage));
                await rights.RecordAsync(checkout, new RoleDecisionId(Guid.NewGuid()), new ApiRightDecision(given, new RoleTrace("Nadia", clock.Now)), Token);
                break;
            case "un dépôt lié dans les réglages":
                bindings = "checkout=acme/checkout";
                break;
            case "son dossier":
                Directory.CreateDirectory(Path.Combine(directory, "team-spaces", "checkout"));
                break;
            case "propositions de son groupe":
                await SubmitAsync(checkout);
                break;
            case "un groupe de Nadia":
                groupsOfNadia.Add("checkout");
                break;
            default:
                Assert.Equal("nom que Nadia lui a donné", origin);
                await journal.RecordAsync(new RoleDecisionId(Guid.NewGuid()),
                    new SpaceDecision(new SpaceChange(SpaceStep.Renaming, NamedSpace.Typed("checkout", "checkout")), new RoleTrace("Nadia", clock.Now)), Token);
                break;
        }
    }

    [When(@"^(?:Claire|Karim), du groupe (\S+), ouvre Foundry$")]
    public async Task Open(string group) => mine = await new ListMyTeamSpacesUseCase(journal, await SignInAsync(group)).HandleAsync(Token);

    [When(@"^Karim, du groupe (\S+), ouvre la liste des espaces$")]
    public async Task OpenList(string group) => listed = await ListAsync(await SignInAsync(group));

    [Then(@"^ses espaces sont « (.+) »$")]
    public void SpacesAre(string expected) => Assert.Equal(expected, string.Join(", ", mine!.Spaces.Select(space => Shown(space.Name, space.DisplayName))));

    [Then(@"^elle n'a aucun espace$")]
    public void NoSpace() => Assert.Empty(mine!.Spaces);

    [Then(@"^(?:elle|il) est Contribut(?:rice|eur) de (\S+)$")]
    public void IsContributor(string space)
    {
        Assert.True(mine!.Spaces.Single(one => one.Name == space).Changeable);
        Assert.Empty(person!.AdministeredTeamSpaces());
    }

    [Then(@"^la liste des espaces montre « (.+) »$")]
    public async Task ListShows(string expected) => Assert.Equal(expected, await ListedTextAsync());

    [Then(@"^la liste des espaces est vide$")]
    public async Task ListIsEmpty() => Assert.Equal(string.Empty, await ListedTextAsync());

    [Then(@"^il lit « (.+) », sans journal, et ne peut rien créer$")]
    public void MemberReads(string expected)
    {
        Assert.Equal(expected, TextOf(listed!));
        Assert.Empty(listed!.Decisions);
        Assert.False(listed.Manageable);
    }

    [Then(@"^le journal des espaces affiche « (.+) »$")]
    public async Task JournalShows(string expected)
    {
        var last = (await ListAsync(await NadiaAsync())).Decisions[0];
        var change = last.Created ? $"{last.Space} créé : {last.To}" : $"{last.Space} : {last.From ?? "aucun"} → {last.To}";
        Assert.Equal(expected, $"{last.Person} · {last.At.ToString(Day, CultureInfo.InvariantCulture)} · {change}");
    }

    [Then(@"^api-paiement appartient toujours à (\S+)$")]
    public async Task StillOwned(string space)
    {
        Assert.Equal([new TeamSpaceId(space)], ConfiguredTeamBindings.Of(bindings, null).Owners().OwnerOf(new RepositoryName(Forge.GitHub, "acme/api-paiement")).Teams);
        Assert.Equal([space], (await ListAsync(await NadiaAsync())).Spaces);
    }

    [Then(@"^(\S+) est toujours Contributeur de (\S+)$")]
    public async Task StillContributor(string group, string space) =>
        Assert.Equal(SpaceRole.Contributor, (await roles.ReadAsync(new TeamSpaceId(space), Token)).StrongestOf([GroupName.Named(group)!]));

    [Then(@"^elle lit « (.+) »$")]
    public void Reads(string expected) => Assert.Equal(expected, refusal switch
    {
        SpaceIdentifierReservedException reserved => French.Text("ui.refusal." + reserved.Message, reserved.Space.Value),
        SpaceUnknownException unknown => French.Text("ui.refusal." + unknown.Message, unknown.Space.Value),
        { } other => French.Text("ui.refusal." + other.Message),
        null => "(aucun refus)",
    });

    [Then(@"^il est refusé car il n'administre pas l'instance$")]
    public void NotAnAdministrator() => Assert.IsType<NotAnAdministratorException>(refusal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string Shown(string space, string? name) => name is null || name == space ? space : $"{name} · {space}";

    private static string TextOf(TeamSpacesViewModel spaces) =>
        string.Join(", ", spaces.Spaces.Select(space => Shown(space, spaces.Names.SingleOrDefault(named => named.Space == space)?.Name)));

    private void At(string day) => clock.Now = new DateTimeOffset(DateOnly.ParseExact(day, Day, CultureInfo.InvariantCulture), new TimeOnly(9, 0), TimeSpan.Zero);

    private Task<ClaimsUserAuthorization> NadiaAsync() => SignInAsync([.. groupsOfNadia]);

    private async Task<ClaimsUserAuthorization> SignInAsync(params string[] groups)
    {
        var given = InstanceRights.Of(await roles.ReadAllAsync(Token), await rights.ReadAllAsync(Token));
        var identity = new ClaimsPrincipal(new ClaimsIdentity(groups.Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group)), "test"));
        return person = new ClaimsUserAuthorization(() => identity, AdministratorsGroup, () => PartnerCompanies.None, () => given);
    }

    private async Task TryAsync(ClaimsUserAuthorization user, Func<ClaimsUserAuthorization, Task> decision) => refusal = await Record.ExceptionAsync(() => decision(user));

    private Task CreateAsync(IUserAuthorization user, string space, string name, string by) => new CreateTeamSpaceUseCase(journal, Existing(), clock, user)
        .HandleAsync(new CreateTeamSpaceCommand(new RoleDecisionId(Guid.NewGuid()), new TypedSpace(space, name), by), Token);

    private Task RenameAsync(IUserAuthorization user, string space, string name, string by) => new RenameTeamSpaceUseCase(journal, Existing(), clock, user)
        .HandleAsync(new RenameTeamSpaceCommand(new RoleDecisionId(Guid.NewGuid()), new TypedSpace(space, name), by), Token);

    private Task<TeamSpacesViewModel> ListAsync(IUserAuthorization user) => new ListTeamSpacesUseCase(journal, Existing(), user).HandleAsync(Token);

    private async Task<string> ListedTextAsync() => TextOf(await ListAsync(await NadiaAsync()));

    private ExistingSpaces Existing() => new(roles, rights,
        new DeclaredTeamSpaces(ConfiguredTeamBindings.Of(bindings, null), new FileSystemTeamSpaceFolders(Path.Combine(directory, "team-spaces"))),
        new ProposalTeamSpaces(proposals), AdministratorsGroup);

    private Task SubmitAsync(TeamSpaceId space) => new SubmitProposalUseCase(proposals, new SignedInUser([space], administrator: false)).HandleAsync(
        new SubmitProposalCommand(new ProposalId("acme-payments-1.0"), space, "acme-payments", "1.0", "acme-payments-1.0",
            [new SubmittedFile("examples/acme-payments-1.0.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(new OperationKey("GET /payments"), "One payment", "nominal")], [], [], [], null), Token);
}
