using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Application.Access.Published;
using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Catalogue;
using Foundry.Toolkit.Messages;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.TeamContext;
using Foundry.SharedKernel.Events;
using Foundry.UnitTest.ApiDeletions;
using Foundry.UnitTest.AutomaticMerge;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Merging = Foundry.Domain.Proposal.AutomaticMerge;

// Bindings of space-archives.feature (A2.2, principle 7), over the ports the modules of the host compose on real files (CatalogueOfTheModules);
// each person is read from the claims of their identity, with the roles in force when they ask, as a request does.
namespace Foundry.UnitTest.SpaceArchives;

[Binding]
[Scope(Tag = "space-archives")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class SpaceArchivesSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string Administrators = "foundry-admins";
    private const string Payments = "paiements";
    private const string Delivery = "livraison";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly MessageBundle English = MessageBundle.For(Language.English);

    private static readonly ProposalId Awaited = new("7f3a9c2e-api-colis");

    private readonly CatalogueOfTheModules host;
    private readonly ScriptedForge forge = new();
    private readonly Dictionary<string, ApiClaimId> claimed = [];
    private ClaimsPrincipal caller = IdentityOf("Nadia");
    private InstanceRights whole = InstanceRights.Undecided;
    private InstanceRights inForce = InstanceRights.Undecided;
    private Func<Task> meanwhile = () => Task.CompletedTask;
    private Func<Task> whileValidating = () => Task.CompletedTask;
    private Exception? refusal;

    public SpaceArchivesSteps()
    {
        host = new CatalogueOfTheModules(RightsRead(() => inForce));
        host.Clock.Now = At("2027-01-12");
    }

    public void Dispose() => host.Dispose();

    [Given(@"^(?:que )?Nadia administre l'instance$")]
    public Task Administrator() => AsAsync("Nadia", () =>
    {
        Port<IUserAuthorization>().RequireAdministrator();
        return Task.CompletedTask;
    });

    [Given(@"^l'espace livraison, affiché « (.+) », dont le dépôt est (\S+)$")]
    public async Task Created(string name, string repository)
    {
        await CreateAsync(Delivery, name);
        await AttachAsync(repository, Delivery);
    }

    [Given(@"^l'espace paiements, connu des seuls réglages, dont le dépôt est acme/paiements-api$")]
    public async Task Bound() => Assert.True(await AsAsync("Nadia", () => Port<IKnownTeamSpaces>().KnowsAsync(new TeamSpaceId(Payments), Token)));

    [Given(@"^(?:que )?Karim est Contributeur de livraison, Claire Contributrice de paiements et Inès Administratrice de paiements$")]
    public async Task People()
    {
        await GiveAsync("Karim", Delivery, SpaceRole.Contributor);
        await GiveAsync("Claire", Payments, SpaceRole.Contributor);
        await GiveAsync("Inès", Payments, SpaceRole.Administrator);
    }

    [Given(@"^(?:que )?le catalogue a été lu$")]
    public Task CatalogueRead() => host.ReadsMicrocksAsync(1);

    [Given(@"^(?:que )?le catalogue n'a pas encore été lu$")]
    public void CatalogueNeverRead() => File.Delete(Path.Combine(Folder, ".catalogue", "internal.json"));

    [Given(@"^(?:que )?Microcks n'a plus (\S+)$")]
    public async Task Lost(string api)
    {
        host.Loses(api);
        await host.ReadsMicrocksAsync(1);
    }

    [Given(@"^(\S+), importée de (\S+?)( et privée| et ouverte à Lumen Bank|)$")]
    [When(@"^Microcks importe (\S+) de (\S+?)()$")]
    public async Task Imported(string api, string repository, string then)
    {
        host.Holds(api, "1.4.0", repository);
        await host.ReadsMicrocksAsync(1);
        if (then == " et privée")
        {
            await Port<IApiVisibilityJournalGateway>().RecordAsync(new ApiName(api), new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
                new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Claire", new TeamSpaceId(Payments)), host.Clock.Now)), Token);
        }
        else if (then.Length > 0)
        {
            host.Companies["Lumen Bank"] = PartnerCompany.Named("Lumen Bank");
            await Port<IPartnerDecisionJournalGateway>().RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(
                new PartnerMove(new PartnerOpening(new ApiName(api), host.Companies["Lumen Bank"].Id), PartnerDecisionKind.Opening), new PartnerDecisionTrace(new PartnerDecider("Claire"), host.Clock.Now)), Token);
        }
    }

    [Given(@"^(?:que )?Nadia affecte (\S+) à (\S+)$")]
    [When(@"^Nadia affecte (\S+) à (\S+)$")]
    public Task Assigned(string api, string space) => AsAsync("Nadia", () => AssignAsync(api, space));

    [Given(@"^(?:que )?Nadia rattache (\S+) à (\S+)$")]
    public Task Attached(string repository, string space) => AsAsync("Nadia", () => AttachAsync(repository, space));

    [When(@"^Nadia rattache (\S+) à (\S+) après avoir lu (\S+)$")]
    public Task AttachedOnceRead(string repository, string space, string read) => AsAsync("Nadia", () => AttachAsync(repository, space, read));

    [Given(@"^(?:que )?Karim peut modifier (\S+) dans livraison$")]
    public Task GivenARight(string api) => AsAsync("Nadia", () => DecideRightAsync(api, ApiRight.Modify));

    [Given(@"^(\S+) (archivé|rétabli) par Nadia$")]
    public async Task Decided(string space, string step)
    {
        await (step == "archivé" ? TriesToArchive("Nadia", space) : TriesToRestore("Nadia", space));
        Assert.Null(refusal);
    }

    [Given(@"^livraison toujours ouvert$")]
    public Task StillOpen() => IsIn("Karim", "Contributeur", Delivery);

    [Given(@"^(\S+) supprimée par Nadia$")]
    public Task Deleted(string api) => AsAsync("Nadia", () => new DeleteApiUseCase(Port<IApiDeletionJournalGateway>(), Port<IDeletableApisGateway>(), host.Clock, Port<IUserAuthorization>())
        .HandleAsync(new DeleteApiCommand(new ApiDeletionDecisionId(Guid.NewGuid()), api, Slugs, "Nadia"), Token));

    [Given(@"^(?:que )?Nadia restaure (\S+)$")]
    [When(@"^Nadia restaure (\S+)$")]
    public Task RestoresApi(string api) => AsAsync("Nadia", () => new RestoreApiUseCase(Port<IApiDeletionJournalGateway>(), Port<IDeletableApisGateway>(), host.Clock, Port<IUserAuthorization>())
        .HandleAsync(new RestoreApiCommand(new ApiDeletionDecisionId(Guid.NewGuid()), api, Slugs, "Nadia"), Token));

    [Given(@"^(?:que )?Claire a demandé à rejoindre livraison$")]
    public async Task Asked()
    {
        await TriesToJoin();
        Assert.Null(refusal);
    }

    [Given(@"^(?:que )?(Karim|Claire) a revendiqué (\S+) pour (\S+)$")]
    public Task Claimed(string person, string api, string space) => AsAsync(person, () => new ClaimApiUseCase(Port<IApiClaimJournalGateway>(), Sources, host.Clock, Port<IUserAuthorization>())
        .HandleAsync(new ClaimApiCommand(claimed[space] = new ApiClaimId(Guid.NewGuid()), new TeamSpaceId(space), new ApiName(api)), Token));

    [Given(@"^l'espace checkout, dont Léa est Contributrice$")]
    public Task AnotherTeam() => AsAsync("Nadia", async () =>
    {
        await CreateAsync("checkout", "Équipe Checkout");
        await GiveAsync("Léa", "checkout", SpaceRole.Contributor);
    });

    [Given(@"^(?:que )?Karim est aussi Contributeur de paiements$")]
    public Task InBoth() => AsAsync("Nadia", () => GiveAsync("Karim", Payments, SpaceRole.Contributor));

    [Given(@"^(?:que )?pendant la validation, Nadia archive livraison$")]
    public void ArchivedMeanwhile() => whileValidating = async () =>
    {
        var request = (caller, whole, inForce);
        await Decided(Delivery, "archivé");
        (caller, whole, inForce) = request;
    };

    [When(@"^(\S+) tente de valider la revendication de (\S+)$")]
    public Task TriesToValidate(string person, string space) => TryAsync(person, () => new ValidateOtherTeamClaimUseCase(
        new InterruptedClaims(Port<IApiClaimJournalGateway>(), whileValidating), OtherTeams, host.Clock, Port<IUserAuthorization>(), new Published(host.Provider))
        .HandleAsync(new ValidateOtherTeamClaimCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), claimed[space]), Token));

    [Given(@"^(?:que )?Nadia valide la revendication de (\S+)$")]
    public Task Validated(string api) => AsAsync("Nadia", async () =>
    {
        var claim = Assert.Single((await WaitingClaimsAsync()).Claims, waiting => waiting.Api == api);
        await new ValidateApiClaimUseCase(Port<IApiClaimJournalGateway>(), Sources, host.Clock, Port<IUserAuthorization>(), new Published(host.Provider))
            .HandleAsync(new ValidateApiClaimCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), new ApiClaimId(claim.Id), PartnersRead.None), Token);
    });

    [Given(@"^(?:que )?pendant l'archivage, Nadia (affecte|rattache) (\S+) à livraison$")]
    public void Meanwhile(string what, string subject) => meanwhile = () => what == "affecte" ? AssignAsync(subject, Delivery) : AttachAsync(subject, Delivery);

    [Given(@"^un jeton de Karim pour livraison$")]
    public Task TokenCreated() => TokenOpens();

    [Given(@"^le pipeline de (\S+) autorisé pour (\S+)$")]
    public Task Trusted(string repository, string api) => Port<IPipelineTrustJournalGateway>().RecordAsync(new RoleDecisionId(Guid.NewGuid()), held => held.Authorise(
        new PipelineAccess(new ApiName(api), GitHub(repository)), new PipelineGrant(new ForgeRepositoryId("101", "7"), new TeamSpaceId(Delivery)), new RoleTrace("Karim", host.Clock.Now)), Token);

    [Given(@"^(?:que )?livraison suit (\S+)$")]
    public async Task Subscribes(string api)
    {
        await Port<ITeamSubscriptionFilesGateway>().ChangeAsync(new TeamSpaceId(Delivery), held => held.Declaring(new SubscriptionSubject(new ApiName(api), null), host.Clock.Now), Token);
        await Told(api);
    }

    [Given(@"^(?:que )?livraison déclare le service (\S+)$")]
    public async Task Declares(string service)
    {
        await WriteAsync("services.yaml", $"services: [{service}]");
        await ToldOfTheService(service);
    }

    [Given(@"^une pull request de livraison dont la fusion automatique attend GitHub$")]
    public async Task AwaitsItsMerge()
    {
        await WriteAsync("config.yaml", "confidenceThreshold: 0.90\nautoAccept: true\nautoMerge: true\nrepositories: { github: [acme/livraison-api] }");
        await Port<IProposalRepository>().SaveAsync(Foundry.Domain.Proposal.Proposal.Submit(Awaited, new TeamSpaceId(Delivery), new ProposedContent(
            new ProposalSubject(ApiIdentity.Of("api-colis", "1.4.0"), new FileStem("api-colis-1.4.0")), new ProposedFiles([new ProposedFile("examples/api-colis.examples.yaml", "kind: APIExamples")]), new CoverageReport([])),
            [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /colis"), new ItemName("colis")), new Provenance("nominal"))]), Token);
        var merge = Merging.Awaiting(Awaited, new TeamSpaceId(Delivery), PullRequest, host.Clock.Now);
        merge.RequestMerge();
        await Port<IAutomaticMergeRepository>().SaveAsync(merge, Token);
        forge.Reports("7", MergeReadiness.Waiting, "c0ffee7", "");
        await RetriesAsync();
        Assert.Equal((1, MergeState.Merging), (forge.StatusReads, (await MergeAsync()).State));
    }

    [When(@"^Foundry relance les fusions en attente, GitHub disant la pull request prête$")]
    public Task Retries()
    {
        forge.Reports("7", MergeReadiness.Ready, "c0ffee7", "");
        return RetriesAsync();
    }

    [Given(@"^une pull request ouverte par livraison$")]
    public async Task Opened()
    {
        await Port<IDeliveredExamplesJournalGateway>().RecordAsync(new TeamSpaceId(Delivery), new ExamplePullRequestOpened(
            new DeliveredExample(new ExampleSubject(ApiIdentity.Of("api-colis", "1.4.0"), new ReviewItemKey(new OperationKey("GET /soldes"), new ItemName("solde"))),
                new ExampleReview(new ExampleProduction("nominal", new ValueOrigins([OriginKind.Contract])), new Reviewer("Karim"))),
            new PullRequestOpening(PullRequest, host.Clock.Now)), Token);
        await Followed();
    }

    [When(@"^Nadia (archive|rétablit) (\S+) le (\S+)$")]
    public async Task Decides(string step, string space, string day)
    {
        host.Clock.Now = At(day);
        await Decided(space, step == "archive" ? "archivé" : "rétabli");
    }

    [When(@"^(\S+) tente d'archiver (\S+)$")]
    public Task TriesToArchive(string person, string space) => TryAsync(person, () =>
        new ArchiveTeamSpaceUseCase(Port<ISpaceArchiveJournalGateway>(), Port<IKnownTeamSpaces>(), new Interrupted(Port<IApisToTransfer>(), meanwhile), host.Clock, Port<IUserAuthorization>())
            .HandleAsync(new ArchiveTeamSpaceCommand(NewId(), space, person), Token));

    [When(@"^(\S+) tente de rétablir (\S+)$")]
    public Task TriesToRestore(string person, string space) =>
        TryAsync(person, () => Port<RestoreTeamSpaceUseCase>().HandleAsync(new RestoreTeamSpaceCommand(NewId(), space, person), Token));

    [When(@"^Nadia consulte (\S+)$")]
    public Task Consults(string space) => TryAsync("Nadia", () => Port<CheckSpaceKnownUseCase>().HandleAsync(new CheckSpaceKnownQuery(new TeamSpaceId(space)), Token));

    [When(@"^Inès tente de lire les espaces archivés$")]
    public Task TriesToList() => TryAsync("Inès", () => ArchivedAsync());

    [When(@"^Nadia tente de créer l'espace (\S+)$")]
    public Task TriesToCreate(string space) => TryAsync("Nadia", () => CreateAsync(space, "Un autre"));

    [When(@"^Nadia tente de renommer (\S+)$")]
    public Task TriesToRename(string space) =>
        TryAsync("Nadia", () => Port<RenameTeamSpaceUseCase>().HandleAsync(new RenameTeamSpaceCommand(NewId(), new TypedSpace(space, "Un autre"), "Nadia"), Token));

    [When(@"^Nadia tente de donner un rôle à (\S+) dans (\S+)$")]
    public Task TriesToGive(string person, string space) => TryAsync("Nadia", () => GiveAsync(person, space, SpaceRole.Reader));

    [When(@"^Nadia tente de rattacher (\S+) à (\S+)$")]
    public Task TriesToAttach(string repository, string space) => TryAsync("Nadia", () => AttachAsync(repository, space));

    [When(@"^Nadia tente de détacher (\S+) de (\S+)$")]
    public Task TriesToDetach(string repository, string space) => TryAsync("Nadia", () => new DetachRepositoryUseCase(
        Port<IRepositoryJournalGateway>(), Port<IPartnerAccess>(), host.Clock, Port<IUserAuthorization>())
        .HandleAsync(new DetachRepositoryCommand(new RepositoryDecisionId(Guid.NewGuid()), new TypedRepository(space, "github", repository), LossesRead.None, "Nadia"), Token));

    [When(@"^Nadia tente de retirer le droit de Karim sur (\S+) dans livraison$")]
    public Task TriesToWithdrawTheRight(string api) => TryAsync("Nadia", () => DecideRightAsync(api, null));

    [When(@"^Nadia tente de retirer (\S+) à l'espace auquel elle est affectée$")]
    public Task TriesToWithdraw(string api) => TryAsync("Nadia", () => new WithdrawApiAssignmentUseCase(
        Port<IAssignmentJournalGateway>(), Port<IAssignmentSources>(), host.Clock, Port<IUserAuthorization>(), new Published(host.Provider))
        .HandleAsync(new WithdrawApiAssignmentCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), api, PartnersRead.None, "Nadia"), Token));

    [When(@"^Nadia tente d'affecter (\S+) à (\S+)$")]
    public Task TriesToAssign(string api, string space) => TryAsync("Nadia", () => AssignAsync(api, space));

    [When(@"^Claire tente de demander à rejoindre livraison$")]
    public Task TriesToJoin() => TryAsync("Claire", () => new AskToJoinUseCase(Port<IJoinRequestJournalGateway>(), Port<IJoinableSpaces>(), SignedIn, host.Clock, Port<IUserAuthorization>())
        .HandleAsync(new AskToJoinCommand(new JoinRequestId(Guid.NewGuid()), new TeamSpaceId(Delivery)), Token));

    [When(@"^le journal des (archivages|affectations) devient illisible$")]
    public Task Damaged(string which)
    {
        var journal = Path.Combine(Folder, ".access", which == "archivages" ? "space-archives.jsonl" : "api-assignments.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(journal)!);
        return File.AppendAllTextAsync(journal, """{"id":"7","step":"frozen"}""" + "\n", Token);
    }

    [Then(@"^(\S+) ne voit plus (\S+)$")]
    public async Task SeesNoLonger(string person, string space) => Assert.DoesNotContain(space, await SpacesOfAsync(person));

    [Then(@"^(\S+) est (Contributeur|Contributrice) de (\S+)$")]
    public async Task IsIn(string person, string role, string space)
    {
        Assert.StartsWith("Contribut", role, StringComparison.Ordinal);
        Assert.Contains(space, await SpacesOfAsync(person));
        Assert.Equal([new TeamSpaceId(space)], await AsAsync(person, () => Task.FromResult(Port<IUserAuthorization>().ChangeableTeamSpaces())));
    }

    [Then(@"^le journal des archivages montre « (.+) »$")]
    public async Task JournalShows(string expected)
    {
        var last = (await AsAsync("Nadia", ArchivedAsync)).Decisions[0];
        Assert.Equal(expected, French.Text(last.Archived ? "ui.admin.spaces.archives.journal.archived" : "ui.admin.spaces.archives.journal.restored", last.Space)
            + " · " + French.Text("ui.admin.spaces.journal.trace", last.Person, last.At.ToString(Day, CultureInfo.InvariantCulture)));
    }

    [Then(@"^l'administration ne liste plus (\S+) parmi les espaces, et le montre archivé par Nadia sous le nom « (.+) »$")]
    public async Task ShownArchived(string space, string name)
    {
        var listed = (await AsAsync("Nadia", () => Port<ListTeamSpacesUseCase>().HandleAsync(Token))).Spaces;
        Assert.Contains(Payments, listed);
        Assert.DoesNotContain(space, listed);
        Assert.Equal([new ArchivedSpaceViewModel(space, name, "Nadia", host.Clock.Now)], (await AsAsync("Nadia", ArchivedAsync)).Spaces);
    }

    [Then(@"^aucun espace n'est archivé$")]
    public async Task NoneArchived() => Assert.Empty((await AsAsync("Nadia", ArchivedAsync)).Spaces);

    [Then(@"^elle lit « (.+) »$")]
    public void Reads(string expected) => Assert.Equal(expected, TextOf(refusal, French));

    [Then(@"^en anglais « (.+) »$")]
    public void ReadsInEnglish(string expected) => Assert.Equal(expected, TextOf(refusal, English));

    [Then(@"^elle est refusée, faute d'administrer l'instance$")]
    public void NotAnAdministrator() => Assert.IsType<NotAnAdministratorException>(refusal);

    [Then(@"^(\S+) est sans propriétaire$")]
    public async Task NoOwner(string api) => Assert.True((await OwnerAsync(api)).IsCommon());

    [Then(@"^(\S+) appartient à (\S+)$")]
    public async Task Belongs(string api, string space) => Assert.Equal(ApiOwner.Of([new TeamSpaceId(space)]), await OwnerAsync(api));

    [Then(@"^(\S+) appartient à livraison et à paiements$")]
    public async Task BelongsToBoth(string api) => Assert.Equal(ApiOwner.Of([new TeamSpaceId(Delivery), new TeamSpaceId(Payments)]), await OwnerAsync(api));

    [Then(@"^Nadia lit que livraison partage (\S+) avec (\S+)$")]
    public async Task Shares(string repository, string with)
    {
        var shared = Assert.Single((await SharedAsync()).Repositories!);
        Assert.Equal(("github", repository, with), (shared.Forge, shared.Repository, Assert.Single(shared.Spaces)));
    }

    [Then(@"^Nadia lit que livraison ne partage aucun dépôt$")]
    public async Task SharesNone() => Assert.Equal([], (await SharedAsync()).Repositories);

    [Then(@"^livraison a pour dépôt (\S+)$")]
    public async Task Holds(string repository) => Assert.Equal([repository], (await Port<IRepositoryJournalGateway>().ReadAsync(Token)).HeldBy(new TeamSpaceId(Delivery)).Select(held => held.Scope.Pattern));

    [Then(@"^Karim peut encore modifier (\S+) dans livraison$")]
    public async Task StillModifies(string api) => Assert.Equal([(new ApiName(api), ApiRight.Modify)], (await RightsInForceAsync()).Select(right => (right.Change.On.Api, right.Change.Right.To!.Value)));

    [Then(@"^livraison ne donne plus aucun droit sur (\S+)$")]
    public async Task GivesNoRight(string api) => Assert.DoesNotContain(await RightsInForceAsync(), right => right.Change.On.Api == new ApiName(api));

    [Then(@"^livraison ne reçoit aucune pull request$")]
    public async Task BoundToNothing() =>
        Assert.False((await Port<ITeamBindings>().RepositoriesOfAsync(new TeamSpaceId(Delivery), Token)).Covers(GitHub("acme/livraison-api")));

    [Then(@"^Claire lit « (.+) » pour livraison$")]
    public async Task ReadsOfTheRequest(string expected) => Assert.Equal(expected, French.Text("ui.join." + (await RequestAsync())!.Standing.ToString().ToLowerInvariant()));

    [Then(@"^Claire peut demander à rejoindre livraison$")]
    public async Task MayJoin() => Assert.Null(await RequestAsync());

    [Then(@"^Nadia n'a aucune demande à accepter$")]
    public async Task NoRequest() => Assert.Empty((await RequestsAsync()).Requests);

    [Then(@"^Nadia a une demande à accepter, de Claire$")]
    public async Task OneRequest() => Assert.Equal("Claire", Assert.Single((await RequestsAsync()).Requests).Person);

    [Then(@"^Karim lit « (.+) » pour (\S+)$")]
    public async Task ReadsOfTheClaim(string expected, string api)
    {
        Assert.Equal(new ClosedApiClaimViewModel(Delivery, "Karim", At("2027-01-12")), Assert.Single(await ClosedClaimsAsync("Karim", api)));
        Assert.Equal(expected, French.Text("ui.claim.closed.archived"));
    }

    [Then(@"^Claire ne lit rien de cette revendication$")]
    public async Task OthersReadNothing() => Assert.Empty(await ClosedClaimsAsync("Claire", "api-stock"));

    [Then(@"^Karim ne lit plus de revendication close$")]
    public async Task NoLongerClosed() => Assert.Empty(await ClosedClaimsAsync("Karim", "api-stock"));

    [Then(@"^Nadia n'a aucune revendication à valider$")]
    public async Task NoClaim() => Assert.Empty((await AsAsync("Nadia", WaitingClaimsAsync)).Claims);

    [Then(@"^(\S+) lit à valider « (.+) »$")]
    public async Task ReadsToValidate(string person, string expected) => Assert.Equal(expected, string.Join(", ", (await ToValidateAsync(person)).Select(one =>
        $"{one.Api} pour {one.Space}{(one.Obstacle is null ? string.Empty : " : " + French.Text("ui.refusal." + one.Obstacle))}")));

    [Then(@"^(\S+) ne lit rien à valider$")]
    public async Task NothingToValidate(string person) => Assert.Empty(await ToValidateAsync(person));

    [Then(@"^livraison (est|n'est plus) un espace de Karim, même relu pendant une validation$")]
    public async Task ReadAgain(string what)
    {
        var now = await AsAsync("Karim", () => OtherTeams.RightsNowAsync(Token));
        Assert.Equal((what == "est", what == "est"), (now.TeamSpaces().Contains(new TeamSpaceId(Delivery)), now.ChangeableTeamSpaces().Contains(new TeamSpaceId(Delivery))));
    }

    [Then(@"^Karim peut revendiquer (\S+) pour livraison$")]
    public async Task MayClaim(string api) => Assert.Equal(new ApiClaimViewModel(true, false, null), await AsAsync("Karim", () =>
        new RetrieveApiClaimUseCase(Port<IKeptApiClaimsGateway>(), Sources, Port<IUserAuthorization>()).HandleAsync(new RetrieveApiClaimQuery(new TeamSpaceId(Delivery), new ApiName(api)), Token)));

    [Then(@"^Lumen Bank ne lit aucune API$")]
    public async Task PartnerReadsNothing() => Assert.Empty(await PartnerApisAsync());

    [Then(@"^Lumen Bank lit (api-\S+)$")]
    public async Task PartnerReads(string api) => Assert.Equal([api], await PartnerApisAsync());

    [Then(@"^le jeton de Karim est refusé$")]
    public async Task TokenRefused()
    {
        var token = await KarimsTokenAsync();
        Assert.Throws<PersonalTokenRefusedException>(() => token.RequireTokenPermission(TokenAbility.Reading));
    }

    [Then(@"^le jeton de Karim ouvre livraison$")]
    public async Task TokenOpens()
    {
        var token = await KarimsTokenAsync();
        token.RequireTokenPermission(TokenAbility.Reading);
        Assert.Equal([new TeamSpaceId(Delivery)], token.TeamSpaces());
    }

    [Then(@"^le pipeline de (\S+) est refusé pour (\S+)$")]
    public Task PipelineRefused(string repository, string api) => Assert.ThrowsAsync<PipelineNotTrustedException>(() => PipelineReadsAsync(repository, api));

    [Then(@"^le pipeline de (\S+) lit le contrat de (\S+)$")]
    public async Task PipelineReads(string repository, string api) => Assert.Contains($"title: {api}", (await PipelineReadsAsync(repository, api)).Content, StringComparison.Ordinal);

    [Then(@"^personne n'est averti pour (\S+)$")]
    public async Task NobodyTold(string api) => Assert.DoesNotContain(await Port<IConsumerTeamsGateway>().SubscribedAsync(Token), one => one.Declaration.IsTo(new ApiName(api)));

    [Then(@"^livraison est averti pour (\S+)$")]
    public async Task Told(string api) => Assert.Contains(await Port<IConsumerTeamsGateway>().SubscribedAsync(Token), one => one.IsOf(new TeamSpaceId(Delivery), new ApiName(api)));

    [Then(@"^aucune pull request n'est suivie$")]
    public async Task NoneFollowed() => Assert.Empty(await FollowedAsync());

    [Then(@"^les pull requests de livraison sont suivies$")]
    public async Task Followed() => Assert.Equal([new TeamSpaceId(Delivery)], await FollowedAsync());

    [Then(@"^la pull request de livraison est toujours notée$")]
    public async Task StillNoted() => Assert.Equal([new TeamSpaceId(Delivery)], await Port<IDeliveredExamplesJournalGateway>().TeamSpacesAsync(Token));

    [Then(@"^personne n'est averti pour le service (\S+)$")]
    public async Task NobodyToldOfTheService(string service) => Assert.Empty(await TeamsOfAsync(service));

    [Then(@"^livraison est averti pour le service (\S+)$")]
    public async Task ToldOfTheService(string service) => Assert.Equal([new TeamSpaceId(Delivery)], await TeamsOfAsync(service));

    [Then(@"^la fusion automatique est arrêtée, le dépôt n'étant plus à livraison$")]
    public async Task MergeStopped() => Assert.Equal((MergeState.Stopped, MergeStopCause.NotTeamRepository), ((await MergeAsync()).State, (await MergeAsync()).Outcome.Cause));

    [Then(@"^GitHub n'a fusionné aucune pull request$")]
    public async Task NothingMerged()
    {
        Assert.Empty(forge.MergedHeads);
        Assert.Equal((1, MergeState.Stopped), (forge.StatusReads, (await MergeAsync()).State));
    }

    [Then(@"^personne ne lit son espace$")]
    public Task NobodyReads() => Assert.ThrowsAsync<ArchivedSpacesUnreadableException>(() => SpacesOfAsync("Karim"));

    [Then(@"^personne ne peut dire à qui est (\S+)$")]
    public async Task OwnerUnread(string api) => Assert.True((await OwnerAsync(api)).IsUnknown());

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static PullRequestLocation PullRequest => new(
        new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "acme/livraison-api", "main"), new BranchName("foundry/7")),
        new Uri("https://github.example/acme/livraison-api/pull/7"), new PullRequestPin("7", new MergeCommit("c0ffee7")));

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static DateTimeOffset At(string day) => DateTimeOffset.Parse(day + "T09:00:00Z", CultureInfo.InvariantCulture);

    private static string AddressOf(string person) => person.ToLowerInvariant().Replace('è', 'e').Replace('é', 'e') + "@acme.example";

    private static RepositoryName GitHub(string repository) => new(Forge.GitHub, repository);

    private static string TextOf(Exception? refused, MessageBundle language) => refused switch
    {
        SpaceOwnsApisException { Apis: var apis } => language.Text("ui.refusal." + refused.Message, apis.Told.Count, string.Join(", ", apis.Told.Select(api => api.Value)), apis.Untold),
        SpaceAlreadyArchivedException already => language.Text("ui.refusal." + refused.Message, already.Space.Value),
        SpaceNotArchivedException not => language.Text("ui.refusal." + refused.Message, not.Space.Value),
        SpaceArchivedException archived => language.Text("ui.refusal." + refused.Message, archived.Space.Value),
        RepositoryNotedByArchivedException noted => language.Text("ui.refusal." + refused.Message, string.Join(", ", noted.Spaces.Select(space => space.Value))),
        SpaceUnknownException unknown => language.Text("ui.refusal." + refused.Message, unknown.Space.Value),
        null => "(aucun refus)",
        _ => language.Text("ui.refusal." + refused.Message),
    };

    /// <summary>The identity of the person as their provider writes it; Nadia administers the instance.</summary>
    private static ClaimsPrincipal IdentityOf(string person) => new(new ClaimsIdentity(
        [
            new("iss", "https://id.acme.example"), new("sub", person), new("preferred_username", person),
            new(ClaimsUserAuthorization.EmailClaim, AddressOf(person)), new(ClaimsUserAuthorization.EmailVerifiedClaim, "true"),
            .. person == "Nadia" ? [new Claim(ClaimsUserAuthorization.GroupsClaim, Administrators)] : Array.Empty<Claim>(),
        ], "test", "preferred_username", ClaimsUserAuthorization.GroupsClaim));

    private string Folder => Path.GetDirectoryName(Path.GetDirectoryName(host.DeletionJournal))!;

    private IReadOnlyCollection<string> Slugs => [.. host.Companies.Values.Select(company => company.Id.Value)];

    private PersonSignedIn SignedIn => new(() => caller, () => host.Clock.Now, Port<IUserAuthorization>(), host.Clock);

    private ApiClaimSources Sources => new(new PersonAtTheWebPage(SignedIn), Port<IKnownTeamSpaces>(), Port<IApiProvenances>(), Port<IAssignableApis>());

    /// <summary>What a person of another team reads (A4.6), for whoever asks now, whatever happens before the rights are read again.</summary>
    private OtherTeamClaimSources OtherTeams
    {
        get
        {
            var person = caller;
            return new OtherTeamClaimSources(Sources, Port<IKeptOtherTeamValidationGateway>(), Port<IRecognisedSpaces>(), Port<IInstanceBindings>(),
                new RightsReadAgain(Port<IKeptRolesGateway>(), Port<IKeptApiRightsGateway>(), Port<IArchivedSpaces>(),
                    now => new ClaimsUserAuthorization(() => person, Administrators, () => PartnerCompanies.None, () => now)),
                Port<IReadersOnceOwned>());
        }
    }

    private T Port<T>() where T : notnull => host.Port<T>();

    private ClaimsUserAuthorization RightsRead(Func<InstanceRights> rights) => new(() => caller, Administrators, () => PartnerCompanies.None, rights);

    /// <summary>What a request of this person does: their rights are read first, the spaces archived with them.</summary>
    private async Task<T> AsAsync<T>(string person, Func<Task<T>> asked) => await AsAsync(IdentityOf(person), asked);

    private Task<bool> AsAsync(string person, Func<Task> asked) => AsAsync(person, async () =>
    {
        await asked();
        return true;
    });

    private async Task<T> AsAsync<T>(ClaimsPrincipal person, Func<Task<T>> asked)
    {
        caller = person;
        whole = InstanceRights.Of(await Port<IKeptRolesGateway>().ReadAllAsync(Token), await Port<IKeptApiRightsGateway>().ReadAllAsync(Token));
        inForce = whole.Archiving(await Port<IArchivedSpaces>().ReadAsync(Token));
        return await asked();
    }

    private async Task TryAsync(string person, Func<Task> asked) => refusal = await Record.ExceptionAsync(() => AsAsync(person, asked));

    private async Task<string[]> SpacesOfAsync(string person) => [.. (await AsAsync(person, () => Port<ListMyTeamSpacesUseCase>().HandleAsync(Token))).Spaces.Select(space => space.Name)];

    private Task<ArchivedSpacesViewModel> ArchivedAsync() => Port<ListArchivedSpacesUseCase>().HandleAsync(new ListArchivedSpacesQuery(), Token);

    private Task CreateAsync(string space, string name) => Port<CreateTeamSpaceUseCase>().HandleAsync(new CreateTeamSpaceCommand(NewId(), new TypedSpace(space, name), "Nadia"), Token);

    private Task GiveAsync(string person, string space, SpaceRole role) =>
        Port<DecideSpaceRoleUseCase>().HandleAsync(new DecideSpaceRoleCommand(NewId(), new TeamSpaceId(space), new RoleChoice(PersonEmail.Named(AddressOf(person))!, role), "Nadia"), Token);

    private Task DecideRightAsync(string api, ApiRight? right) => Port<DecideApiRightUseCase>().HandleAsync(new DecideApiRightCommand(
        NewId(), new TeamSpaceId(Delivery), new ApiRightChoice(new HeldApi(PersonEmail.Named(AddressOf("Karim"))!, new ApiName(api)), right), "Nadia"), Token);

    private async Task<IReadOnlyList<ApiRightDecision>> RightsInForceAsync() => (await Port<IApiRightJournalGateway>().ReadAsync(new TeamSpaceId(Delivery), Token)).InForce();

    private async Task WriteAsync(string file, string text)
    {
        var folder = Directory.CreateDirectory(Path.Combine(Folder, "teams", Delivery, ".foundry")).FullName;
        await File.WriteAllTextAsync(Path.Combine(folder, file), text + "\n", Token);
    }

    private async Task<IReadOnlyList<TeamSpaceId>> TeamsOfAsync(string service) => (await Port<IConsumerTeamsGateway>().DeclaredAsync(Token)).TeamsDeclaring(new ServiceName(service));

    private Task RetriesAsync() => new MergeAutomaticallyUseCase(
        Port<IProposalRepository>(), new MergesOnForge(Port<IAutomaticMergeRepository>(), forge), Port<IMergeSources>(), Port<IDecisionJournals>(), Port<ProposalLocks>())
        .HandleAsync(new RetryAutomaticMergesCommand(PassId.New()), Token);

    private async Task<MergeStatus> MergeAsync() => (await Port<IAutomaticMergeRepository>().FindAsync(Awaited, new TeamSpaceId(Delivery), Token))!.Status();

    private Task<ApiClaimsViewModel> WaitingClaimsAsync() =>
        new ListApiClaimsUseCase(Port<IKeptApiClaimsGateway>(), Sources, Port<IUserAuthorization>()).HandleAsync(new ListApiClaimsQuery(), Token);

    private async Task<IReadOnlyList<OtherTeamClaimViewModel>> ToValidateAsync(string person) => (await AsAsync(person, () =>
        new ListOtherTeamClaimsUseCase(Port<IKeptApiClaimsGateway>(), OtherTeams, Port<IUserAuthorization>()).HandleAsync(new ListOtherTeamClaimsQuery(), Token))).Claims;

    private Task<SharedRepositoriesViewModel> SharedAsync() =>
        AsAsync("Nadia", () => Port<ListSharedRepositoriesUseCase>().HandleAsync(new ListSharedRepositoriesQuery(new TeamSpaceId(Delivery)), Token));

    private Task AttachAsync(string repository, string space, params string[] read) => new AttachRepositoryUseCase(Port<IRepositoryJournalGateway>(), Port<IKnownTeamSpaces>(), host.Clock, Port<IUserAuthorization>())
        .HandleAsync(new AttachRepositoryCommand(new RepositoryDecisionId(Guid.NewGuid()), new TypedRepository(space, "github", repository), new ConfirmedSpaces([.. read.Select(one => new TeamSpaceId(one))]), "Nadia"), Token);

    private Task AssignAsync(string api, string space) => new AssignApiUseCase(
        Port<IAssignmentJournalGateway>(), Port<IAssignmentSources>(), host.Clock, Port<IUserAuthorization>(), new Published(host.Provider))
        .HandleAsync(new AssignApiCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), api, space, new PartnersRead([]), "Nadia"), Token);

    private async Task<ApiOwner> OwnerAsync(string api) => (await Port<IKeptCatalogueGateway>().ReadAsync(Token))!.Entries.Named(new ApiName(api))!.Import.Owner;

    private async Task<MyJoinRequestViewModel?> RequestAsync() => (await AsAsync("Claire", () =>
        new ListJoinableSpacesUseCase(Port<IJoinRequestJournalGateway>(), Port<IJoinableSpaces>(), SignedIn, Port<IUserAuthorization>()).HandleAsync(Token)))
        .Spaces.Single(space => space.Space == Delivery).Request;

    private Task<JoinRequestsViewModel> RequestsAsync() => AsAsync("Nadia", () => Port<ListJoinRequestsUseCase>().HandleAsync(Token));

    private async Task<IReadOnlyList<ClosedApiClaimViewModel>> ClosedClaimsAsync(string person, string api) => (await AsAsync(person, () =>
        new ListClosedApiClaimsUseCase(Port<IKeptApiClaimsGateway>(), Sources, new FormerTeamSpaces(RightsRead(() => whole), Port<IArchivedSpaces>()), Port<IUserAuthorization>())
            .HandleAsync(new ListClosedApiClaimsQuery(new ApiName(api)), Token))).Claims;

    private async Task<string[]> PartnerApisAsync()
    {
        await CatalogueModule.PartnerProjectionPassOf(host.Provider)(PassId.New(), Token);
        return [.. ((await Port<IKeptPartnerCataloguesGateway>().ReadAsync(host.Companies["Lumen Bank"].Id, Token))?.Catalogue.Apis ?? []).Select(api => api.Name.Value)];
    }

    private Task<IUserAuthorization> KarimsTokenAsync() => AsAsync(
        PersonalTokenIdentity.Of(new TokenBearer(new IdentifiedPerson(new PersonId("https://id.acme.example", "Karim"), new PersonStanding("Karim", [PersonEmail.Named(AddressOf("Karim"))!])),
            new TokenScope(new TeamSpaceId(Delivery), TokenAbility.Reading)), "preferred_username"),
        () => Task.FromResult(Port<IUserAuthorization>()));

    private Task<PipelineContract> PipelineReadsAsync(string repository, string api) =>
        new ReadPipelineContractUseCase(Port<ITrustedPipelinesGateway>(), Port<IPipelineSources>(), Port<IPipelineContracts>())
            .HandleAsync(new ReadPipelineContractQuery(new ApiName(api), new WorkflowRun(new WorkflowRepository("101", repository), new WorkflowStart("refs/heads/main", "push"))), Token);

    private ValueTask<IReadOnlyList<TeamSpaceId>> FollowedAsync() => ProposalModule.FollowedDeliveriesOf(host.Provider).TeamSpacesAsync(Token);

    /// <summary>The APIs to transfer, read; something else happens before the decision is recorded.</summary>
    private sealed class Interrupted(IApisToTransfer apis, Func<Task> meanwhile) : IApisToTransfer
    {
        public async Task<SpaceHoldings> ReadAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
        {
            var read = await apis.ReadAsync(teams, cancellationToken);
            await meanwhile();
            return read;
        }
    }

    /// <summary>The claims, read; something else happens before a validation is recorded.</summary>
    private sealed class InterruptedClaims(IApiClaimJournalGateway claims, Func<Task> meanwhile) : IApiClaimJournalGateway
    {
        public Task<Foundry.Domain.TeamContext.ApiClaims> ReadAsync(CancellationToken cancellationToken) => claims.ReadAsync(cancellationToken);

        public Task RecordAsync(Func<Foundry.Domain.TeamContext.ApiClaims, CancellationToken, Task<ApiClaimEntry>> decide, CancellationToken cancellationToken) =>
            claims.RecordAsync(decide, cancellationToken);

        public async Task ValidateAsync(ApiAssignmentDecisionId id, Func<Foundry.Domain.TeamContext.ApiClaims, CancellationToken, Task<ApiClaimAnswer>> decide, CancellationToken cancellationToken)
        {
            await meanwhile();
            await claims.ValidateAsync(id, decide, cancellationToken);
        }
    }

    /// <summary>What a decision publishes, handled as the modules wire it.</summary>
    private sealed class Published(IServiceProvider modules) : IDomainEventPublisher
    {
        public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken) where TEvent : IDomainEvent
        {
            await using var scope = modules.CreateAsyncScope();
            foreach (var handler in scope.ServiceProvider.GetServices<IDomainEventHandler<TEvent>>())
            {
                await handler.HandleAsync(domainEvent, cancellationToken);
            }
        }
    }
}
