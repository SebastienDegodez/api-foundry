using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Shared;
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
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Reqnroll;

// Bindings of space-repositories.feature (A2.8): Nadia administers the instance and attaches, detaches and lists the repositories of
// the team spaces through the use cases, kept in the real file journal beside the settings of the instance. The last pass wrote the
// catalogue before any decision: who owns an API is read from it as every reader of Foundry does.
namespace Foundry.UnitTest.SpaceRepositories;

[Binding]
[Scope(Tag = "space-repositories")]
public sealed class SpaceRepositoriesSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string AdministratorsGroup = "foundry-admins";
    private const string OnAzureDevOps = "azure-devops";
    private const string OnGitHub = "github";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-space-repositories-").FullName;
    private readonly string folders = Directory.CreateTempSubdirectory("foundry-space-repositories-folders-").FullName;
    private readonly PassTime clock = new();
    private readonly List<string> settings = [];
    private readonly List<string> told = [];
    private readonly Dictionary<string, CatalogueEntry> imported = [];
    private readonly Dictionary<string, PartnerCompany> companies = [];
    private RepositoryJournal? journal;
    private Func<Task> meanwhile = () => Task.CompletedTask;
    private Exception? refusal;

    public void Dispose()
    {
        Directory.Delete(directory, recursive: true);
        Directory.Delete(folders, recursive: true);
    }

    [Given(@"^les espaces (\S+) et (\S+)$")]
    public async Task Spaces(string first, string second)
    {
        await Space(first);
        await Space(second);
    }

    [Given(@"^l'espace (\S+)$")]
    public Task Space(string space) => new FileSpaceJournal(directory).RecordAsync(new RoleDecisionId(Guid.NewGuid()),
        new SpaceDecision(new SpaceChange(SpaceStep.Creation, NamedSpace.Typed(space, space)), new RoleTrace("Nadia", clock.Now)), Token);

    [Given(@"^(\S+), importée de (\S+?)(?:, qui n'est rattaché à rien)?$")]
    public Task Imported(string api, string repository) => PassAsync(api, new RepositoryName(Forge.GitHub, repository));

    [Given(@"^(\S+), importée de (\S+) sur Azure DevOps$")]
    public Task ImportedFromAzure(string api, string repository) => PassAsync(api, new RepositoryName(Forge.AzureDevOps, repository));

    [Given(@"^(\S+), importée de (\S+) et de (\S+)$")]
    public Task ImportedFromTwo(string api, string first, string second) => PassAsync(api, new RepositoryName(Forge.GitHub, first), new RepositoryName(Forge.GitHub, second));

    [Given(@"^(\S+) est ouverte à (.+)$")]
    public async Task Open(string api, string company)
    {
        companies.TryAdd(company, PartnerCompany.Named(company));
        await new FilePartnerDecisionJournal(directory).RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(
            new PartnerMove(new PartnerOpening(new ApiName(api), companies[company].Id), PartnerDecisionKind.Opening), new PartnerDecisionTrace(new PartnerDecider("Claire"), clock.Now)), Token);
    }

    [Given(@"^(\S+) est privée$")]
    public Task Private(string api) => new FileVisibilityJournal(directory).RecordAsync(new ApiName(api), new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Claire", new TeamSpaceId("paiements")), clock.Now)), Token);

    [Given(@"^(?:que )?Nadia a affecté (\S+) à (\S+)$")]
    public Task Assigned(string api, string space) => Journal().Assignments.RecordAsync(new ApiAssignmentDecisionId(Guid.NewGuid()), (held, _) => Task.FromResult(
        held.Assign(new ApiAssignment(new ApiName(api), new TeamSpaceId(space)), [], PartnersRead.None, new ApiAssignmentTrace("Nadia", clock.Now))), Token);

    [When(@"^Nadia confirme le détachement de (\S+) de (\S+), ayant lu « (.+) »$")]
    public Task ConfirmDetachment(string repository, string space, string read) => TryAsync(() => DetachAsync(Nadia(), repository, space, "Nadia", new LossesRead(read.Split(", "))));

    [Given(@"^(?:que )?Karim, administrateur de l'instance, détache (\S+) de (\S+) au même instant$")]
    public void DetachedMeanwhile(string repository, string space) => meanwhile = async () =>
    {
        meanwhile = () => Task.CompletedTask;
        await DetachAsync(Nadia(), repository, space, "Karim");
    };

    [Given(@"^(\S+), rattaché à (\S+) par les réglages de l'instance$")]
    public void Configured(string repository, string space)
    {
        settings.Add($"{space}={repository}");
        journal = null;
    }

    [Given(@"^une ligne du journal des dépôts que rien ne permet de lire$")]
    public async Task Damaged()
    {
        Directory.CreateDirectory(Path.Combine(directory, ".access"));
        await File.AppendAllTextAsync(Path.Combine(directory, ".access", "repositories.jsonl"), """{"id":"7","step":"moved","space":"paiements"}""" + "\n", Token);
    }

    [Given(@"^(?:que )?Nadia a rattaché (\S+) à (\S+) le (\S+)$")]
    [When(@"^Nadia rattache (\S+) à (\S+) le (\S+)$")]
    public async Task Attached(string repository, string space, string day)
    {
        await Attach(repository, space, day);
        Assert.Null(refusal);
    }

    [When(@"^Nadia rattache (\S+) d'Azure DevOps à (\S+) le (\S+)$")]
    public async Task AttachedFromAzure(string repository, string space, string day)
    {
        At(day);
        await TryAsync(() => AttachAsync(Nadia(), new TypedRepository(space, OnAzureDevOps, repository), [], "Nadia"));
        Assert.Null(refusal);
    }

    [When(@"^Nadia tente de rattacher (\S+) à (\S+) le (\S+)$")]
    public async Task Attach(string repository, string space, string day)
    {
        At(day);
        await TryAsync(() => AttachAsync(Nadia(), new TypedRepository(space, OnGitHub, repository), [], "Nadia"));
    }

    [When(@"^Nadia confirme le rattachement de (\S+) à (\S+), ayant lu « (.+) »$")]
    public Task Confirm(string repository, string space, string read) =>
        TryAsync(() => AttachAsync(Nadia(), new TypedRepository(space, OnGitHub, repository), read.Split(", "), "Nadia"));

    [Given(@"^(?:que )?Nadia a lu « (.+) », puis Karim, administrateur de l'instance, a rattaché (\S+) à (\S+)$")]
    public Task AttachedMeanwhile(string read, string repository, string space) =>
        AttachAsync(Nadia(), new TypedRepository(space, OnGitHub, repository), [read], "Karim");

    [When(@"^Nadia détache (\S+) de (\S+) le (\S+)$")]
    public async Task Detached(string repository, string space, string day)
    {
        await Detach(repository, space, day);
        Assert.Null(refusal);
    }

    [When(@"^Nadia tente de détacher (\S+) de (\S+) le (\S+)$")]
    public async Task Detach(string repository, string space, string day)
    {
        At(day);
        await TryAsync(() => DetachAsync(Nadia(), repository, space, "Nadia"));
    }

    [When(@"^Inès, administratrice de paiements seulement, tente de rattacher (\S+) à (\S+)$")]
    public Task InesAttaches(string repository, string space) => TryAsync(() => AttachAsync(Ines(), new TypedRepository(space, OnGitHub, repository), [], "Inès"));

    [When(@"^Inès, administratrice de paiements seulement, tente de détacher (\S+) de (\S+)$")]
    public Task InesDetaches(string repository, string space) => TryAsync(() => DetachAsync(Ines(), repository, space, "Inès"));

    [When(@"^Inès, administratrice de paiements seulement, tente de lire les dépôts de (\S+)$")]
    public Task InesLists(string space) => TryAsync(() => ListAsync(Ines(), space));

    [Then(@"^elle est refusée car elle n'administre pas l'instance$")]
    public void NotAnAdministrator() => Assert.IsType<NotAnAdministratorException>(refusal);

    [Then(@"^elle lit « (.+) »$")]
    public void Reads(string expected) => Assert.Equal(expected, refusal switch
    {
        AttachedSpaceUnknownException unknown => French.Text("ui.refusal." + unknown.Message, unknown.Space),
        RepositoryAttachedElsewhereException shared => French.Text("ui.refusal." + shared.Message, Text(shared.Owners)),
        RepositoryCoveredElsewhereException covered => French.Text("ui.refusal." + covered.Message, Text(covered.Owners)),
        PartnersLoseAccessException losing => French.Text("ui.refusal." + losing.Message,
            string.Join(", ", losing.Lost.Select(one => $"{one.Api.Value} ({string.Join(", ", one.Partners.Select(partner => partner.Name))})"))),
        { } other => French.Text("ui.refusal." + other.Message),
        null => "(aucun refus)",
    });

    [Then(@"^(\S+) appartient à (.+)$")]
    public async Task BelongsTo(string api, string spaces) => Assert.Equal(spaces, Text((await OwnerAsync(api)).Teams));

    [Then(@"^aucun refus$")]
    public void NotRefused() => Assert.Null(refusal);

    [Then(@"^(\S+) n'appartient plus à (\S+)$")]
    public async Task BelongsNoMore(string api, string space)
    {
        Assert.DoesNotContain(new TeamSpaceId(space), (await OwnerAsync(api)).Teams);
        Assert.Empty(await new TeamSpaceApis(Catalogue()).OwnedByAsync(new TeamSpaceId(space), [new TeamSpaceId(space)], Token));
    }

    [Then(@"^personne ne sait à qui (\S+) appartient, et aucun espace ne peut la changer$")]
    public async Task OwnerUnknown(string api)
    {
        var owner = await OwnerAsync(api);
        Assert.True(owner.IsUnknown());
        Assert.False(owner.Admits(new TeamSpaceId("paiements")));
    }

    [Then(@"^les dépôts de (\S+) sont « (.+) »$")]
    public async Task RepositoriesAre(string space, string expected) => Assert.Equal(expected, await ListedTextAsync(space));

    [Then(@"^(\S+) n'a aucun dépôt$")]
    public async Task NoRepository(string space) => Assert.Equal(string.Empty, await ListedTextAsync(space));

    [Then(@"^le journal des dépôts de (\S+) affiche « (.+) »$")]
    public async Task JournalShows(string space, string expected)
    {
        var last = (await ListAsync(Nadia(), space)).Decisions[0];
        Assert.Equal(expected, $"{last.Person} · {last.At.ToString(Day, CultureInfo.InvariantCulture)} · {last.Repository} {(last.Attached ? "rattaché" : "détaché")}");
    }

    [Given(@"^Claire, Contributrice de (\S+), choisit (\S+) pour lire un contrat$")]
    public async Task Chooses(string space, string repository) => Assert.Equal(1, (await FindAsync(space, repository)).Count);

    [Then(@"^Claire ne peut plus choisir (\S+) pour lire un contrat$")]
    public async Task ChoosesNoMore(string repository) => await Assert.ThrowsAsync<RepositoryNotReachedException>(() => FindAsync("paiements", repository));

    [Then(@"^choisir (\S+) pour lire un contrat de (\S+) échoue$")]
    public async Task ChoiceFails(string repository, string space) => await Assert.ThrowsAsync<TeamRepositoriesUnreadableException>(() => FindAsync(space, repository));

    [Then(@"^lire le dossier d'équipe de (\S+) échoue$")]
    public async Task TeamFolderFails(string space)
    {
        var files = new FileSystemTeamFolder(folders);
        await Assert.ThrowsAsync<TeamRepositoriesUnreadableException>(() => new RetrieveTeamFolderUseCase(files, files, new TeamRepositoryReads(files, Journal()), Contributor.OfTheTeam)
            .HandleAsync(new RetrieveTeamFolderQuery(new TeamSpaceId(space)), Token));
    }

    [Then(@"^les noms à taire aux partenaires sont inconnus$")]
    public async Task NamesUnknown() => Assert.Null(await NamesAsync());

    [Then(@"^(\S+) fait partie des noms à taire aux partenaires$")]
    public async Task NameWithheld(string repository) => Assert.Contains(new RepositoryName(Forge.GitHub, repository), (await NamesAsync())!.Repositories);

    [Then(@"^l'exploitant lit une seule fois pourquoi$")]
    public void OperatorTold() => Assert.Contains("the journal of the repositories of the team spaces cannot be read", Assert.Single(told), StringComparison.Ordinal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string Text(IEnumerable<TeamSpaceId> spaces) => string.Join(", ", spaces.Select(space => space.Value));

    private static ClaimsUserAuthorization Nadia() => SignedIn(InstanceRights.Of(InstanceRoles.Undecided, []), AdministratorsGroup);

    private static ClaimsUserAuthorization Ines() => SignedIn(InstanceRights.Of(InstanceRoles.Of([Domain.Access.SpaceRoles.Of(new TeamSpaceId("paiements"),
        [new RoleDecision(new RoleChange(GroupName.Named("GRP-INES")!, new RoleReplacement(null, SpaceRole.Administrator)), new RoleTrace("Nadia", DateTimeOffset.UnixEpoch))])]), []), "GRP-INES");

    private static ClaimsUserAuthorization SignedIn(InstanceRights given, string group)
    {
        var identity = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimsUserAuthorization.GroupsClaim, group)], "test"));
        return new ClaimsUserAuthorization(() => identity, AdministratorsGroup, () => PartnerCompanies.None, () => given);
    }

    private void At(string day) => clock.Now = new DateTimeOffset(DateOnly.ParseExact(day, Day, CultureInfo.InvariantCulture), new TimeOnly(9, 0), TimeSpan.Zero);

    private async Task TryAsync(Func<Task> decision) => refusal = await Record.ExceptionAsync(decision);

    private RepositoryJournal Journal() =>
        journal ??= new RepositoryJournal(new FileRepositoryLines(directory), ConfiguredTeamBindings.Of(string.Join(",", settings), null), told.Add);

    private Task AttachAsync(IUserAuthorization user, TypedRepository typed, IReadOnlyCollection<string> read, string by) =>
        new AttachRepositoryUseCase(Journal(), new KnownTeamSpaces(new FileSpaceJournal(directory), Existing(), user), clock, user)
            .HandleAsync(new AttachRepositoryCommand(new RepositoryDecisionId(Guid.NewGuid()), typed, new ConfirmedSpaces([.. read.Select(space => new TeamSpaceId(space))]), by), Token);

    private Task DetachAsync(IUserAuthorization user, string repository, string space, string by, LossesRead? read = null) => new DetachRepositoryUseCase(new BusyJournal(this), Partners(), clock, user)
        .HandleAsync(new DetachRepositoryCommand(new RepositoryDecisionId(Guid.NewGuid()), new TypedRepository(space, OnGitHub, repository), read ?? LossesRead.None, by), Token);

    private CataloguePartnerAccess Partners() => new(new VisibleKeptCatalogue(Catalogue(), new FileVisibilityJournal(directory)),
        new FilePartnerDecisionJournal(directory), new PartnersOf([.. companies.Values]));

    private Task<SpaceRepositoriesViewModel> ListAsync(IUserAuthorization user, string space) => new ListSpaceRepositoriesUseCase(Journal(), user).HandleAsync(new ListSpaceRepositoriesQuery(space), Token);

    private async Task<string> ListedTextAsync(string space) => string.Join(", ",
        (await ListAsync(Nadia(), space)).Repositories.Select(one => one.Configured ? $"{one.Repository} · {French.Text("ui.admin.spaces.repositories.configured")}" : one.Repository));

    private Task<FoundContractsViewModel> FindAsync(string space, string repository) => new FindRepositoryContractsUseCase(new OneContract(), Journal(), Contributor.OfTheTeam)
        .FindAsync(new FindRepositoryContractsQuery(new TeamSpaceId(space), RepositoryBranch.Of(Forge.GitHub, repository, "main"), new ContractFilePattern("**/*.yaml")), Token).AsTask();

    private ValueTask<KnownTeamNames?> NamesAsync() => new TeamSpaceNames(new FileSystemTeamNames(folders), Journal()).KnownAsync(Token);

    private CatalogueOwnedNow Catalogue() => new(new FileCatalogueStore(directory), new TeamSpaceRepositoryOwners(Journal()));

    private async Task<ApiOwner> OwnerAsync(string api) => (await Catalogue().ReadAsync(Token))!.Entries.Named(new ApiName(api))!.Import.Owner;

    private Task PassAsync(string api, params RepositoryName[] read)
    {
        imported[api] = new CatalogueEntry(new ServedApi(ApiIdentity.Of(api, "1.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(),
            new ImportOrigin(new ImportDate(clock.Now), new ImportRepositories(null, new ImportingRepositories([.. read], [])))));
        return new FileCatalogueStore(directory).WriteAsync(InternalCatalogue.Of(imported.Values, clock.Now), Token);
    }

    private ExistingSpaces Existing() => new(new FileRoleJournal(directory), new FileApiRightJournal(directory),
        new DeclaredTeamSpaces(Journal(), new FileSystemTeamSpaceFolders(folders)), new FileStateSpaces(directory), AdministratorsGroup, told.Add);

    /// <summary>A forge whose every repository holds one contract.</summary>
    private sealed class OneContract : IBranchFiles
    {
        public ValueTask<BranchFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) => new(new BranchFiles(["payments.yaml"], false));
    }

    /// <summary>The real journal, whose lock another administrator took first: what the decision read before is no longer so.</summary>
    private sealed class BusyJournal(SpaceRepositoriesSteps steps) : IRepositoryJournalGateway
    {
        public Task<Domain.TeamContext.SpaceRepositories> ReadAsync(CancellationToken cancellationToken) => steps.Journal().ReadAsync(cancellationToken);

        public Task<Domain.TeamContext.ApiAssignments> AssignmentsAsync(CancellationToken cancellationToken) => steps.Journal().AssignmentsAsync(cancellationToken);

        public async Task RecordAsync(RepositoryDecisionId id, Func<Domain.TeamContext.SpaceRepositories, RepositoryDecision> decide, CancellationToken cancellationToken)
        {
            await steps.meanwhile();
            await steps.Journal().RecordAsync(id, decide, cancellationToken);
        }
    }
}
