using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
using Foundry.Toolkit.Messages;
using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.SharedKernel.Events;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

// Bindings of api-assignments.feature (A4.1, A4.3): Nadia administers the instance and assigns, transfers and withdraws the APIs
// through the use cases, kept in the real file journals. The last pass wrote the catalogue before any decision, and Microcks holds the
// same APIs: who owns one, and who may change it, is read as every reader of Foundry does.
namespace Foundry.UnitTest.ApiAssignments;

[Binding]
[Scope(Tag = "api-assignments")]
public sealed class ApiAssignmentsSteps : IDisposable, IMicrocksContractsGateway, IDomainEventPublisher, IPartnerCompaniesGateway, IAssignmentJournalGateway
{
    private const string Day = "yyyy-MM-dd";
    private const string AdministratorsGroup = "foundry-admins";
    private const string KarimAddress = "karim@acme.example";
    private const string Content = "openapi: 3.0.3";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-api-assignments-").FullName;
    private readonly PassTime clock = new();
    private readonly List<string> told = [];
    private readonly Dictionary<string, ImportedApi> imported = [];
    private readonly Dictionary<string, PartnerCompany> companies = [];
    private readonly InMemoryContractReader contracts = new();
    private readonly List<string> groupsOfNadia = [AdministratorsGroup];
    private string? settings;
    private RepositoryJournal? repositories;
    private Func<Task> meanwhile = () => Task.CompletedTask;
    private bool microcksAnswers = true;
    private Exception? refusal;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^les espaces (\S+) et (\S+)$")]
    public async Task Spaces(string first, string second)
    {
        foreach (var space in new[] { first, second })
        {
            await new FileSpaceJournal(directory).RecordAsync(new RoleDecisionId(Guid.NewGuid()),
                new SpaceDecision(new SpaceChange(SpaceStep.Creation, NamedSpace.Typed(space, space)), new RoleTrace("Nadia", clock.Now)), Token);
        }
    }

    [Given(@"^(\S+), rattaché à (\S+) par les réglages de l'instance$")]
    public void Configured(string repository, string space) => settings = $"{space}={repository}";

    [Given(@"^(\S+), importée sans dépôt rattaché$")]
    public Task ImportedAlone(string api) => PassAsync(api, "1.0", "acme/" + api);

    [Given(@"^(\S+), importée de (\S+)$")]
    public Task ImportedFrom(string api, string repository) => PassAsync(api, "1.0", repository);

    [Given(@"^(\S+), importée de (\S+) et privée$")]
    public async Task ImportedPrivate(string api, string repository)
    {
        await PassAsync(api, "1.0", repository);
        await new FileVisibilityJournal(directory).RecordAsync(new ApiName(api), new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
            new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Claire", new TeamSpaceId("checkout")), clock.Now)), Token);
    }

    [Given(@"^(\S+), importée sans dépôt rattaché et privée$")]
    public Task ImportedAlonePrivate(string api) => ImportedPrivate(api, "acme/" + api);

    [When(@"^(\S+) disparaît du catalogue$")]
    public async Task Gone(string api)
    {
        imported.Remove(api);
        await PassAsync();
    }

    [When(@"^(\S+) revient en version (\S+), importée de (\S+)$")]
    public Task Back(string api, string version, string repository) => PassAsync(api, version, repository);

    [Given(@"^(\S+) est ouverte à (.+)$")]
    public async Task Open(string api, string company)
    {
        companies.TryAdd(company, PartnerCompany.Named(company));
        await new FilePartnerDecisionJournal(directory).RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(
            new PartnerMove(new PartnerOpening(new ApiName(api), companies[company].Id), PartnerDecisionKind.Opening), new PartnerDecisionTrace(new PartnerDecider("Claire"), clock.Now)), Token);
    }

    [Given(@"^(?:que )?Nadia a lu « (.+) », puis (\S+) est ouverte à (.+)$")]
    public Task OpenedMeanwhile(string read, string api, string company) => Open(api, company);

    [Given(@"^(?:que )?(\S+) s'ouvre à (.+) pendant que la décision s'enregistre$")]
    public void OpenedWhileRecording(string api, string company) => meanwhile = () => Open(api, company);

    [When(@"^Nadia se donne un rôle dans (\S+)$")]
    public void GivesHerselfARole(string space) => groupsOfNadia.Add(space);

    [Given(@"^Karim, Lecteur de (\S+), a reçu le droit « Modifier » sur la seule (\S+)$")]
    public async Task GivenOneApi(string space, string api)
    {
        var (spaceId, karim, trace) = (new TeamSpaceId(space), PersonEmail.Named(KarimAddress)!, new RoleTrace("Nadia", clock.Now));
        await new FileRoleJournal(directory).RecordAsync(spaceId, new RoleDecisionId(Guid.NewGuid()),
            new RoleDecision(new RoleChange(karim, new RoleReplacement(null, SpaceRole.Reader)), trace), Token);
        var rights = new FileApiRightJournal(directory);
        await rights.RecordAsync(spaceId, new RoleDecisionId(Guid.NewGuid()), (await rights.ReadAsync(spaceId, Token)).Decide(new HeldApi(karim, new ApiName(api)), ApiRight.Modify, trace)!, Token);
        await CanChange(space, api);
    }

    [Given(@"^une ligne du journal des affectations que rien ne permet de lire$")]
    public async Task Damaged()
    {
        Directory.CreateDirectory(Path.Combine(directory, ".access"));
        await File.AppendAllTextAsync(Path.Combine(directory, ".access", "api-assignments.jsonl"), """{"id":"7","step":"claimed","api":"api-facture","space":"paiements"}""" + "\n", Token);
    }

    [When(@"^Microcks ne répond plus$")]
    public void MicrocksDown() => microcksAnswers = false;

    [Given(@"^(?:que )?Nadia a affecté (\S+) à (\S+) le (\S+)$")]
    [When(@"^Nadia affecte (\S+) à (\S+) le (\S+)$")]
    public async Task Assigned(string api, string space, string day)
    {
        await Assign(api, space, day);
        Assert.Null(refusal);
    }

    [When(@"^Nadia tente d'affecter (\S+) à (\S+) le (\S+)$")]
    public async Task Assign(string api, string space, string day)
    {
        At(day);
        await TryAsync(async () => await AssignAsync(await NadiaAsync(), api, space, PartnersRead.None, "Nadia"));
    }

    [When(@"^Nadia confirme l'affectation d'(\S+) à (\S+), ayant lu « (.+) »$")]
    public Task Confirm(string api, string space, string read) => TryAsync(async () => await AssignAsync(await NadiaAsync(), api, space,
        new PartnersRead([.. read.Split(", ").Select(name => PartnerCompany.Named(name).Id.Value)]), "Nadia"));

    [When(@"^Nadia retire l'affectation d'(\S+) le (\S+)$")]
    public async Task Withdrawn(string api, string day)
    {
        await Withdraw(api, day);
        Assert.Null(refusal);
    }

    [When(@"^Nadia tente de retirer l'affectation d'(\S+) le (\S+)$")]
    public async Task Withdraw(string api, string day)
    {
        At(day);
        await TryAsync(async () => await WithdrawAsync(await NadiaAsync(), api, "Nadia"));
    }

    [When(@"^Nadia confirme le retrait de l'affectation d'(\S+), ayant lu « Ouverte à (.+) : cet accès suit l'API »$")]
    public Task ConfirmFollowed(string api, string company) => ConfirmWithdrawalAsync(api, PartnerCompany.Named(company).Id.Value);

    [When(@"^Nadia confirme le retrait de l'affectation d'(\S+), ayant lu « (.+) n'y aura plus accès »$")]
    public Task ConfirmLost(string api, string company) => ConfirmWithdrawalAsync(api, $"{PartnerCompany.Named(company).Id.Value}:{api}");

    [Given(@"^(?:que )?(\S+) est rattaché à (\S+) par un administrateur$")]
    public Task AttachedByAnother(string repository, string space) =>
        Repositories().RecordAsync(new RepositoryDecisionId(Guid.NewGuid()), held => held.Attach(Held(repository, space), new ConfirmedSpaces([]), Karim()), Token);

    [When(@"^un autre administrateur détache (\S+) de (\S+)$")]
    public Task DetachedByAnother(string repository, string space) =>
        Repositories().RecordAsync(new RepositoryDecisionId(Guid.NewGuid()), held => held.Detach(Held(repository, space), Karim()), Token);

    [Given(@"^(?:que )?(\S+) est détaché de (\S+) pendant que la décision s'enregistre$")]
    public void DetachedWhileRecording(string repository, string space) => meanwhile = () => DetachedByAnother(repository, space);

    [When(@"^une ligne du journal des dépôts ne se lit plus$")]
    public Task RepositoriesDamaged() => File.AppendAllTextAsync(Path.Combine(directory, ".access", "repositories.jsonl"), """{"id":"7","step":"moved","space":"paiements"}""" + "\n", Token);

    /// <summary>What the zone writes from the list, before anything is decided.</summary>
    [Then(@"^avant de retirer l'affectation d'(\S+), Nadia lit « (.+) »$")]
    public async Task ReadsBefore(string api, string expected)
    {
        var one = Assert.Single((await ListAsync(await NadiaAsync())).Apis, listed => listed.Api == api);
        var names = one.Partners.Select(partner => partner.Name).ToList();
        Assert.Equal(expected, one.LostOnceWithdrawn
            ? string.Join(". ", names.Select(name => French.Text("ui.admin.apis.confirm.withdraw.lost", name)))
            : French.Text("ui.refusal.ApiOpenToPartners", string.Join(", ", names)));
    }

    [Then(@"^aucun refus$")]
    public void NotRefused() => Assert.Null(refusal);

    [When(@"^Inès, administratrice de paiements seulement, tente de affecter (\S+) à (\S+)$")]
    public Task InesAssigns(string api, string space) => TryAsync(async () => await AssignAsync(await InesAsync(), api, space, PartnersRead.None, "Inès"));

    [When(@"^Inès, administratrice de paiements seulement, tente de retirer l'affectation d'(\S+)$")]
    public Task InesWithdraws(string api) => TryAsync(async () => await WithdrawAsync(await InesAsync(), api, "Inès"));

    [When(@"^Inès, administratrice de paiements seulement, tente de lire les affectations$")]
    public Task InesLists() => TryAsync(async () => await ListAsync(await InesAsync()));

    [Then(@"^elle est refusée car elle n'administre pas l'instance$")]
    public void NotAnAdministrator() => Assert.IsType<NotAnAdministratorException>(refusal);

    [Then(@"^elle lit « (.+) »$")]
    public void Reads(string expected) => Assert.Equal(expected, refusal switch
    {
        AttachedSpaceUnknownException unknown => French.Text("ui.refusal." + unknown.Message, unknown.Space),
        AssignedApiUnknownException unknown => French.Text("ui.refusal." + unknown.Message, unknown.Api),
        PartnersLoseAccessException { Lost: [var lost] } => French.Text("ui.refusal." + PartnersLoseAccessException.Reason, $"{lost.Api.Value} ({string.Join(", ", lost.Partners.Select(partner => partner.Name))})"),
        ApiOpenToPartnersException open => French.Text("ui.refusal." + open.Message, string.Join(", ", open.Partners.Select(partner => partner.Name))),
        { } other => French.Text("ui.refusal." + other.Message),
        null => "(aucun refus)",
    });

    [Given(@"^les API sans propriétaire sont « (.+) »$")]
    [Then(@"^les API sans propriétaire sont « (.+) »$")]
    public async Task Ownerless(string expected) =>
        Assert.Equal(expected, string.Join(", ", (await ListAsync(await NadiaAsync())).Apis.Where(one => one.Ownerless).Select(one => one.Api)));

    [Then(@"^aucune API n'est sans propriétaire$")]
    public Task NoneOwnerless() => Ownerless(string.Empty);

    [Given(@"^la page d'(\S+) montre (\S+) comme équipe$")]
    [Then(@"^la page d'(\S+) montre (\S+) comme équipe$")]
    public async Task PageShows(string api, string space)
    {
        Assert.Equal([new TeamSpaceId(space)], (await OwnerAsync(api)).Teams);
        Assert.Equal([new TeamSpaceId(space)], (await Owned().OfImportedAsync(imported[api].Api, Token)).Teams);
    }

    [Then(@"^(\S+) n'a plus de propriétaire$")]
    public async Task NoOwner(string api) => Assert.True((await OwnerAsync(api)).IsCommon());

    [Then(@"^personne ne sait à qui (\S+) appartient$")]
    public async Task OwnerUnknown(string api) => Assert.True((await OwnerAsync(api)).IsUnknown());

    [Then(@"^le journal des affectations affiche « (.+) »$")]
    public async Task JournalShows(string expected)
    {
        var last = (await ListAsync(await NadiaAsync())).Decisions[0];
        Assert.Equal(expected, $"{last.Person} · {last.At.ToString(Day, CultureInfo.InvariantCulture)} · {last.Api} {(last.Assigned ? "affectée à" : "retirée de")} {last.Space}");
    }

    [Then(@"^le journal des droits de (\S+) affiche « (.+) »$")]
    public async Task RightsJournalShows(string space, string expected)
    {
        var last = (await new FileApiRightJournal(directory).ReadAsync(new TeamSpaceId(space), Token)).Journal()[0];
        Assert.Null(last.Change.Right.To);
        Assert.Equal(expected, $"{last.Trace.Person} · {last.Trace.At.ToString(Day, CultureInfo.InvariantCulture)} · {last.Change.On.Api.Value} : droit retiré à {last.Change.On.Holder.Value}");
    }

    [Then(@"^aucun droit sur (\S+) ne reste dans (\S+)$")]
    public async Task NoRightLeft(string api, string space) =>
        Assert.DoesNotContain((await new FileApiRightJournal(directory).ReadAsync(new TeamSpaceId(space), Token)).InForce(), given => given.Change.On.Api == new ApiName(api));

    [Then(@"^Claire, Contributrice de (\S+), peut modifier (\S+)$")]
    public async Task ClaireChanges(string space, string api) => await ChangeAsync(await MemberAsync(space), space, api);

    [Then(@"^Karim, Contributeur de (\S+) seulement, ne peut plus modifier (\S+)$")]
    public async Task ContributorChangesNoMore(string space, string api) =>
        await Assert.ThrowsAsync<ApiOwnedByAnotherTeamException>(async () => await ChangeAsync(await MemberAsync(space), space, api));

    [Then(@"^Karim, Lecteur de (\S+), peut encore modifier (\S+)$")]
    public async Task CanChange(string space, string api) => await ChangeAsync(await KarimAsync(), space, api);

    [Then(@"^Karim ne peut plus modifier (\S+)$")]
    public async Task ChangesNoMore(string api)
    {
        var refused = await Record.ExceptionAsync(async () => await ChangeAsync(await KarimAsync(), "checkout", api));
        Assert.IsType<ReaderMayNotChangeException>(refused);
    }

    [Then(@"^(\S+) reste ouverte à (.+)$")]
    public async Task StaysOpen(string api, string company) =>
        Assert.True((await new FilePartnerDecisionJournal(directory).ReadAsync(Token)).IsOpen(new PartnerOpening(new ApiName(api), companies[company].Id)));

    [Then(@"^l'affectation d'(\S+) à (\S+) se lit encore, ouverte à Lumen Bank$")]
    public async Task StillRead(string api, string space)
    {
        var one = Assert.Single((await ListAsync(await NadiaAsync())).Apis, listed => listed.Api == api);
        Assert.Equal((null, false, space), (one.Version, one.Ownerless, one.AssignedTo));
        Assert.Equal(["Lumen Bank"], one.Partners.Select(partner => partner.Name));
    }

    [Then(@"^Nadia lit encore l'affectation d'(\S+) à (\S+)$")]
    public async Task ReadAgain(string api, string space)
    {
        var listed = await ListAsync(await NadiaAsync());
        Assert.Equal(space, Assert.Single(listed.Apis, one => one.Api == api).AssignedTo);
        Assert.Equal((api, space), (listed.Decisions[0].Api, listed.Decisions[0].Space));
    }

    [Then(@"^(\S+) reste affectée à (\S+)$")]
    public async Task StillAssigned(string api, string space) => Assert.Equal(new TeamSpaceId(space), (await Journal().ReadAsync(Token)).InForce().SpaceOf(new ApiName(api)));

    [Then(@"^(\S+) n'est plus affectée à aucun espace$")]
    public async Task AssignedNoMore(string api) => Assert.Null((await Journal().ReadAsync(Token)).InForce().SpaceOf(new ApiName(api)));

    [Given(@"^Nadia ne lit pas le nom d'(\S+) dans les affectations$")]
    [Then(@"^Nadia ne lit pas le nom d'(\S+) dans les affectations$")]
    public async Task NotNamed(string api)
    {
        var listed = await ListAsync(await NadiaAsync());
        Assert.DoesNotContain(api, listed.Apis.Select(one => one.Api).Concat(listed.Decisions.Select(decision => decision.Api)));
    }

    [Then(@"^Karim, Contributeur de (\S+) seulement, ne peut pas proposer un contrat d'(\S+)$")]
    public async Task ProposesNoContract(string space, string api) => await Assert.ThrowsAsync<ApiOwnedByAnotherTeamException>(() => ProposeAsync(space, api));

    [Then(@"^Karim, Contributeur de (\S+) seulement, ne peut pas proposer un contrat d'(\S+) car le journal ne se lit plus$")]
    public async Task ProposesNothing(string space, string api) => await Assert.ThrowsAsync<ApiAssignmentsUnreadableException>(() => ProposeAsync(space, api));

    [Then(@"^Claire, Contributrice de (\S+), peut proposer un contrat d'(\S+)$")]
    public Task ProposesAContract(string space, string api) => ProposeAsync(space, api);

    [Then(@"^les noms à taire aux partenaires sont inconnus$")]
    public async Task NamesUnknown() => Assert.Null(await NamesAsync());

    [Then(@"^(\S+) fait partie des noms à taire aux partenaires$")]
    public async Task NameWithheld(string space) => Assert.Contains(space, (await NamesAsync())!.Names);

    [Then(@"^l'exploitant lit une seule fois pourquoi$")]
    public void OperatorTold() => Assert.Contains("the journal of the assignments of the APIs cannot be read", Assert.Single(told), StringComparison.Ordinal);

    ValueTask<ContractDocument?> IMicrocksContractsGateway.ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        new(new ContractDocument(api.Name.Value + ".yaml", Content));

    ValueTask<IReadOnlyList<ImportedApi>> IMicrocksContractsGateway.ImportedApisAsync(CancellationToken cancellationToken) =>
        microcksAnswers ? new([.. imported.Values]) : throw new MicrocksUnavailableException();

    ValueTask<IReadOnlyList<ImportedApi>> IMicrocksContractsGateway.ServedApisAsync(CancellationToken cancellationToken) =>
        ((IMicrocksContractsGateway)this).ImportedApisAsync(cancellationToken);

    Task<PartnerCompanies> IPartnerCompaniesGateway.ReadAsync(CancellationToken cancellationToken) => new PartnersOf([.. companies.Values]).ReadAsync(cancellationToken);

    Task<Foundry.Domain.TeamContext.ApiAssignments> IKeptAssignmentsGateway.ReadAsync(CancellationToken cancellationToken) => Journal().ReadAsync(cancellationToken);

    /// <summary>The real journal, under whose lock something else happens before the decision is made.</summary>
    Task<ApiAssignmentDecision?> IAssignmentJournalGateway.RecordAsync(ApiAssignmentDecisionId id,
        Func<Foundry.Domain.TeamContext.ApiAssignments, CancellationToken, Task<ApiAssignmentDecision>> decide, CancellationToken cancellationToken) =>
        Journal().RecordAsync(id, async (held, token) =>
        {
            await meanwhile();
            return await decide(held, token);
        }, cancellationToken);

    /// <summary>The one handler of the decision, as the publisher of the request runs it.</summary>
    Task IDomainEventPublisher.PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
    {
        var rights = new FileApiRightJournal(directory);
        return new WithdrawReassignedApiRightsHandler(rights, rights, new CatalogueSpaceApis(new TeamSpaceApis(Catalogue())))
            .HandleAsync(Assert.IsType<ApiAssignmentDecided>(domainEvent), cancellationToken);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<ClaimsUserAuthorization> NadiaAsync() => SignedInAsync([.. groupsOfNadia.Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group))]);

    private Task<ClaimsUserAuthorization> MemberAsync(string space) => SignedInAsync(new Claim(ClaimsUserAuthorization.GroupsClaim, space));

    private Task<ClaimsUserAuthorization> KarimAsync() =>
        SignedInAsync(new Claim(ClaimsUserAuthorization.EmailClaim, KarimAddress), new Claim(ClaimsUserAuthorization.EmailVerifiedClaim, "true"));

    private async Task<ClaimsUserAuthorization> InesAsync()
    {
        await new FileRoleJournal(directory).RecordAsync(new TeamSpaceId("paiements"), new RoleDecisionId(Guid.NewGuid()),
            new RoleDecision(new RoleChange(GroupName.Named("GRP-INES")!, new RoleReplacement(null, SpaceRole.Administrator)), new RoleTrace("Nadia", clock.Now)), Token);
        return await SignedInAsync(new Claim(ClaimsUserAuthorization.GroupsClaim, "GRP-INES"));
    }

    private async Task<ClaimsUserAuthorization> SignedInAsync(params Claim[] claims)
    {
        var identity = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        var given = InstanceRights.Of(await new FileRoleJournal(directory).ReadAllAsync(Token), await new FileApiRightJournal(directory).ReadAllAsync(Token));
        return new ClaimsUserAuthorization(() => identity, AdministratorsGroup, () => PartnerCompanies.None, () => given);
    }

    private void At(string day) => clock.Now = new DateTimeOffset(DateOnly.ParseExact(day, Day, CultureInfo.InvariantCulture), new TimeOnly(9, 0), TimeSpan.Zero);

    private static SpaceRepository Held(string repository, string space) => new TypedRepository(space, "github", repository).Read();

    private RepositoryTrace Karim() => new("Karim", clock.Now);

    private Task ConfirmWithdrawalAsync(string api, string read) => TryAsync(async () => await WithdrawAsync(await NadiaAsync(), api, "Nadia", new PartnersRead([read])));

    private async Task TryAsync(Func<Task> decision) => refusal = await Record.ExceptionAsync(decision);

    /// <summary>What the spaces hold, the settings of the instance told by the first steps.</summary>
    private RepositoryJournal Repositories() => repositories ??= new RepositoryJournal(new FileRepositoryLines(directory), ConfiguredTeamBindings.Of(settings, null), told.Add);

    private AssignmentJournal Journal() => Repositories().Assignments;

    private AssignmentSources Sources(IUserAuthorization user) => new(
        new KnownTeamSpaces(new FileSpaceJournal(directory), new ExistingSpaces(new FileRoleJournal(directory), new FileApiRightJournal(directory),
            new DeclaredTeamSpaces(Repositories(), new FileSystemTeamSpaceFolders(directory)), new FileStateSpaces(directory), AdministratorsGroup, told.Add), user),
        new CatalogueAssignableApis(Catalogue(), new FilePartnerDecisionJournal(directory), this), Repositories());

    private Task AssignAsync(IUserAuthorization user, string api, string space, PartnersRead read, string by) =>
        new AssignApiUseCase(this, Sources(user), clock, user, this).HandleAsync(new AssignApiCommand(NewId(), api, space, read, by), Token);

    private Task WithdrawAsync(IUserAuthorization user, string api, string by, PartnersRead? read = null) =>
        new WithdrawApiAssignmentUseCase(this, Sources(user), clock, user, this).HandleAsync(new WithdrawApiAssignmentCommand(NewId(), api, read ?? PartnersRead.None, by), Token);

    private Task<ApiAssignmentsViewModel> ListAsync(IUserAuthorization user) => new ListApiAssignmentsUseCase(Journal(), Sources(user), user).HandleAsync(new ListApiAssignmentsQuery(), Token);

    private static ApiAssignmentDecisionId NewId() => new(Guid.NewGuid());

    private VisibleKeptCatalogue Catalogue() => new(
        new CatalogueOwnedNow(new FileCatalogueStore(directory), new TeamSpaceRepositoryOwners(Repositories())), new FileVisibilityJournal(directory));

    private OwnedApis Owned() => new(this, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(Repositories())), contracts);

    private async Task<ApiOwner> OwnerAsync(string api) => (await Catalogue().ReadAsync(Token))!.Entries.Named(new ApiName(api))!.Import.Owner;

    /// <summary>A person changes this API for a space: their right in it, then the right of the space on the API.</summary>
    private async Task ChangeAsync(ClaimsUserAuthorization user, string space, string api)
    {
        user.RequireChange(new TeamSpaceId(space), new ApiName(api));
        Assert.NotNull(await new RetrieveChangeableImportedContractUseCase(Owned(), this, new NoHiddenApis(), Contributor.OfTheTeam).RetrieveAsync(new TeamSpaceId(space), imported[api].Api, Token));
    }

    private Task ProposeAsync(string space, string api) =>
        Owned().RequireChangeOfAsync(new TeamSpaceId(space), new ContractDocument(api + ".yaml", Content), Token).AsTask();

    private ValueTask<KnownTeamNames?> NamesAsync() => new TeamSpaceNames(new FileSystemTeamNames(directory), Repositories()).KnownAsync(Token);

    private Task PassAsync(string api, string version, string repository)
    {
        imported[api] = new ImportedApi(ApiIdentity.Of(api, version), [new RepositoryName(Forge.GitHub, repository)], []);
        contracts.Prepare(api + ".yaml", ContractMother.RestContract($"{api} {version}", [new Foundry.Domain.SharedKernel.OperationKey("GET /items")]));
        return PassAsync();
    }

    private Task PassAsync() => new FileCatalogueStore(directory).WriteAsync(InternalCatalogue.Of(
        [.. imported.Values.Select(one => new CatalogueEntry(new ServedApi(one.Api, ApiProtocol.Rest), new ApiImport(ApiOwner.Common(),
            new ImportOrigin(new ImportDate(clock.Now), new ImportRepositories(null, new ImportingRepositories([.. one.Repositories], []))))))], clock.Now), Token);
}
