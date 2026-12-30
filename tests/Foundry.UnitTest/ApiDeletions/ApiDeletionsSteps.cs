using Foundry.UnitTest.AgentCards;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.DomainEvents;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
using Foundry.Infrastructure.Traffic;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

// Bindings of api-deletions.feature (A2.9), over the ports the modules of the host compose (CatalogueOfTheModules).
namespace Foundry.UnitTest.ApiDeletions;

[Binding]
[Scope(Tag = "api-deletions")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ApiDeletionsSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string Payments = "paiements";

    private static readonly string[] OperationsServed = ["GET /soldes", "GET /clients"];
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly CatalogueOfTheModules host = new(Claire);
    private readonly SearchCatalogueUseCase search;
    private SignedInUser nadia = SignedInUser.Administrator();
    private Exception? refusal;

    public ApiDeletionsSteps()
    {
        search = new SearchCatalogueUseCase(Port<IKeptCatalogueGateway>(), SearchedIn.Of(Port<IKeptApiOperationsGateway>()), NoAgentCards.Instance, new AgentCardReader(), Claire);
    }

    public void Dispose() => host.Dispose();

    [Given(@"^l'API (\S+) en version (\S+), propriété de paiements$")]
    public Task Imported(string api, string version)
    {
        host.Holds(api, version, "acme/paiements-api");
        return host.ReadsMicrocksAsync(1);
    }

    [Given(@"^l'API api-legacy n'a plus de propriétaire$")]
    public Task NoOwner()
    {
        host.Holds("api-legacy", "2.0.0", "acme/orpheline");
        return host.ReadsMicrocksAsync(1);
    }

    [Given(@"^l'API (\S+), sans contrat, proposée par paiements$")]
    public async Task WithoutContract(string api)
    {
        var store = Port<ICatalogueStoreGateway>();
        var kept = (await store.ReadAsync(Token))!;
        await store.WriteAsync(InternalCatalogue.Of(kept.Entries.With([CatalogueEntry.WithoutContract(new ServedApi(ApiIdentity.Of(api, "1.0.0"), ApiProtocol.Rest), ApiOwner.Of([new TeamSpaceId(Payments)]),
            new ContractProposal(new Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(DateTimeOffset.UnixEpoch, null)), new ProposedShape([])))]),
            new CataloguePass(host.Clock.Now, VersionComparisons.None)), Token);
    }

    [Given(@"^(?:que )?l'API (\S+) est ouverte à (.+)$")]
    public Task Open(string api, string company)
    {
        host.Companies.TryAdd(company, PartnerCompany.Named(company));
        return Port<IPartnerDecisionJournalGateway>().RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(
            new PartnerMove(new PartnerOpening(new ApiName(api), host.Companies[company].Id), PartnerDecisionKind.Opening), new PartnerDecisionTrace(new PartnerDecider("Claire"), host.Clock.Now)), Token);
    }

    [Given(@"^(?:que )?l'API (\S+) est refermée à (.+)$")]
    public Task Close(string api, string company) => Port<IPartnerDecisionJournalGateway>().RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(
        new PartnerMove(new PartnerOpening(new ApiName(api), host.Companies[company].Id), PartnerDecisionKind.Closing), new PartnerDecisionTrace(new PartnerDecider("Claire"), host.Clock.Now)), Token);

    [Given(@"^un dépôt bac à sable déclaré$")]
    public Task Sandbox() => Port<ISandboxRepositoryJournalGateway>().RecordAsync(new SandboxDeclarationId(Guid.NewGuid()),
        new SandboxRepository(new RepositoryName(Forge.GitHub, "acme/sandbox"), new PartnerDecisionTrace(new PartnerDecider("Nadia"), host.Clock.Now)), Token);

    [Given(@"^(?:que )?la passe des mocks tourne$")]
    [When(@"^la passe des mocks tourne$")]
    public Task WritesMocks()
    {
        // What is decided after a pass is decided later than what it wrote.
        host.Clock.Now = host.Clock.Now.AddMinutes(1);
        return Port<ProjectPartnerMocksUseCase>().HandleAsync(new ProjectPartnerMocksCommand(PassId.New()), Token);
    }

    [Given(@"^(?:que )?paiements a publié un guide de (\S+) qui dit « (.+) »$")]
    public async Task Guide(string api, string explanation)
    {
        var (key, at) = (new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/paiements-api"), new PullRequestNumber(42)), host.Clock.Now);
        var changed = new ChangedOperation(new OperationName(new OperationKey("GET /soldes"), new OperationId("solde.lire")),
            new OperationChanges([PaymentsProposal.Change("request", "body.reason", "required", string.Empty, "added", "breaking")]));
        var proposal = PaymentsProposal.Of(key, "3.0.0", at, [changed]);
        proposal = proposal with { Subject = proposal.Subject with { Api = new ApiName(api) } };
        var store = Port<ICatalogueStoreGateway>();
        await store.WriteAsync(InternalCatalogue.Of((await store.ReadAsync(Token))!.Entries, new CataloguePass(at, VersionComparisons.Of([proposal]))), Token);
        await Port<IMigrationGuideJournalGateway>().RecordAsync(new ApiName(api), new MigrationGuideReview(MigrationGuideId.Of(proposal, new NamedChange(changed.Name, changed.Changes.First())),
            new GuideVerdict(new GuideReviewer(new TeamSpaceId(Payments), at), new PublishedGuide(new GuideExplanation(explanation), null))), Token);
    }

    [Given(@"^(?:que )?Nadia n'est plus de paiements$")]
    public void NoLongerOfTheTeam() => nadia = SignedInUser.Administrator();

    [Given(@"^(?:que )?Nadia est administratrice de l'instance et Claire Contributrice de paiements$")]
    public void People() => Assert.True(nadia.AdministersTheInstance() && !Claire.AdministersTheInstance());

    [Given(@"^(?:que )?Nadia a lu les partenaires de api-legacy$")]
    public async Task HasRead() => Assert.Equal(["Lumen Bank"], Assert.Single((await ListAsync(nadia)).Apis, api => api.Api == "api-legacy").Partners.Select(partner => partner.Name));

    [Given(@"^(?:que )?l'API (\S+) est privée, Nadia étant de paiements$")]
    public Task PrivateToHer(string api)
    {
        nadia = SignedInUser.AdministratorAndMemberOf(Payments);
        return Private(api);
    }

    [Given(@"^(?:que )?l'API (\S+) est privée$")]
    public Task Private(string api) => VisibleAsync(api, ApiVisibility.Private);

    [Given(@"^(?:que )?l'API (\S+) est publique$")]
    public Task Public(string api) => VisibleAsync(api, ApiVisibility.Public);

    [Given(@"^(?:que )?l'opération « (.+) » de (\S+) est masquée aux partenaires$")]
    public Task Masked(string operation, string api) => Port<IPartnerDecisionJournalGateway>().RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerMaskDecision(
        new PartnerMaskMove(new ApiMask(new ApiName(api), new PartnerMask(new MaskedOperation(new OperationKey(operation)), null)), PartnerMaskKind.Masking),
        new PartnerDecisionTrace(new PartnerDecider("Claire"), host.Clock.Now)), Token);

    [Given(@"^(\S+) supprimée par Nadia$")]
    public async Task Deleted(string api)
    {
        await WritesOutside();
        await DeleteAsync(nadia, api, [.. host.Companies.Values.Select(company => company.Id.Value)]);
        Assert.Null(refusal);
    }

    [When(@"^(Nadia|Claire) supprime (\S+)(?: le )?(\S*)(?:, )?(n'ayant lu aucun partenaire|ayant lu .+|)$")]
    public Task Deletes(string person, string api, string day, string read)
    {
        host.Clock.Now = day.Length > 0 ? At(day) : host.Clock.Now;
        return DeleteAsync(Of(person), api, SlugsOf(read));
    }

    [When(@"^(Nadia|Claire) rétablit (\S+)(?: le )?(\S*)(?:, )?(n'ayant lu aucun partenaire|ayant lu .+|)$")]
    public async Task Restores(string person, string api, string day, string read)
    {
        host.Clock.Now = day.Length > 0 ? At(day) : host.Clock.Now;
        refusal = await Record.ExceptionAsync(() => new RestoreApiUseCase(Port<IApiDeletionJournalGateway>(), Port<IDeletableApisGateway>(), host.Clock, Of(person))
            .HandleAsync(new RestoreApiCommand(new ApiDeletionDecisionId(Guid.NewGuid()), api, SlugsOf(read), person), Token));
    }

    [When(@"^Claire lit les API supprimées$")]
    public async Task ClaireLists() => refusal = await Record.ExceptionAsync(() => ListAsync(Claire));

    [When(@"^Foundry relit Microcks (une|trois) fois$")]
    public Task ReadsAgain(string times) => host.ReadsMicrocksAsync(times == "une" ? 1 : 3);

    [When(@"^Microcks importe (\S+) en version (\S+)$")]
    public void Imports(string api, string version) => host.Holds(api, version, "acme/paiements-api");

    [When(@"^Microcks perd (\S+)$")]
    public void Loses(string api) => host.Loses(api);

    [When(@"^la passe des partenaires tourne$")]
    public Task WritesOutside() => CatalogueModule.PartnerProjectionPassOf(host.Provider)(PassId.New(), Token);

    [When(@"^le journal des suppressions devient illisible$")]
    public Task Damaged() => File.AppendAllTextAsync(host.DeletionJournal, """{"id":"7","step":"archived"}""" + "\n", Token);

    [Then(@"^le catalogue montre (?:seulement )?(\S+)(?: et )?(\S*)$")]
    public async Task Shows(string first, string second)
    {
        var shown = (await new ReadCatalogueUseCase(Port<IKeptCatalogueGateway>(), Port<IKeptApiOperationsGateway>(), new StalenessThreshold(TimeSpan.FromDays(7)), host.Clock, Claire)
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), Token)).Apis.Select(api => api.Api.Name.Value);
        Assert.Equal(new[] { first, second }.Where(api => api.Length > 0), shown);
    }

    [Then(@"^la recherche de « (.+) » ne trouve rien$")]
    public async Task FindsNothing(string text) => Assert.Equal(0, (await FoundAsync(text)).Total);

    [Then(@"^la recherche de « (.+) » trouve (\S+)$")]
    public async Task Finds(string text, string api) => Assert.Equal(api, (await FoundAsync(text)).Results[0].Api.Name.Value);

    [Then(@"^le journal des suppressions montre « (.+) »$")]
    public async Task JournalShows(string expected)
    {
        var last = (await ListAsync(nadia)).Decisions[0];
        Assert.Equal(expected, string.Join(", ",
            French.Text(last.Deleted ? "ui.admin.deletions.journal.deleted" : "ui.admin.deletions.journal.restored", last.Api), last.Person, last.At.ToString(Day, CultureInfo.InvariantCulture)));
    }

    [Then(@"^(la suppression|le rétablissement) est refusée? en nommant (.+)$")]
    public void RefusedNaming(string decision, string names)
    {
        var unread = Assert.IsType<ApiReadByPartnersException>(refusal);
        Assert.Equal(names, string.Join(", ", unread.Partners.Select(partner => partner.Name)));
        Assert.Equal(decision == "la suppression" ? "DeletedApiReadByPartners" : "RestoredApiReadByPartners", unread.Message);
    }

    [Then(@"^la suppression est refusée, l'API étant inconnue$")]
    public void RefusedUnknown() => Assert.IsType<ApiNotInCatalogueException>(refusal);

    [Then(@"^la suppression est refusée, l'API étant déjà supprimée$")]
    public void RefusedTwice() => Assert.IsType<ApiAlreadyDeletedException>(refusal);

    [Then(@"^le rétablissement est refusé, l'API n'étant pas supprimée$")]
    public void RefusedNotDeleted() => Assert.IsType<ApiNotDeletedException>(refusal);

    [Then(@"^elle est refusée, faute d'administrer l'instance$")]
    public void RefusedToOthers() => Assert.IsType<NotAnAdministratorException>(refusal);

    [Then(@"^Foundry garde (\S+) en version (\S+)$")]
    public async Task Keeps(string api, string version) => Assert.Equal(version, (await Port<ICatalogueStoreGateway>().ReadAsync(Token))!.Entries.Named(new ApiName(api))!.Api.Identity.Version.Value);

    [Then(@"^l'administration montre « (.+) » parmi les API supprimées$")]
    public async Task ListsDeleted(string expected)
    {
        var listed = await ListAsync(nadia);
        var api = Assert.Single(listed.Deleted);
        Assert.Equal(expected.Trim(), French.Text("ui.admin.deletions.what", api.Api, api.Version ?? string.Empty).Trim());
        Assert.DoesNotContain(listed.Apis, one => one.Api == api.Api);
    }

    [Then(@"^l'administration dit que (\S+) était à (\S+)$")]
    public async Task OwnedBefore(string api, string space) => Assert.Equal([space], Assert.Single((await ListAsync(nadia)).Deleted, one => one.Api == api).Teams);

    [Then(@"^le mock de (\S+) pour (.+) est en version (\S+)$")]
    public async Task MockIn(string api, string company, string version) => Assert.Equal(version, (await MockOfAsync(api, company))?.Files.Version.Value);

    [Then(@"^(.+) n'a aucun mock de (\S+)$")]
    public async Task NoMock(string company, string api) => Assert.Null(await MockOfAsync(api, company));

    [Then(@"^Lumen Bank (lit « .+ »|ne lit aucun texte) dans le guide de (\S+)$")]
    public async Task ReadsGuide(string what, string api) => Assert.Equal(what == "ne lit aucun texte" ? null : what["lit « ".Length..^" »".Length],
        Assert.Single((await PartnerViewAsync(Port<IKeptPartnerCataloguesGateway>())).Content(new ApiName(api))!.Changes.SelectMany(version => version.Changes)).Guide.Text.Explanation);

    [Then(@"^l'administration annonce que (.+) reverra api-legacy$")]
    public async Task Announces(string company) =>
        Assert.Equal([new OutsideReaderViewModel(host.Companies[company].Id.Value, company)], Assert.Single((await ListAsync(nadia)).Deleted).Partners);

    [Then(@"^l'administration ne nomme pas (\S+)$")]
    public async Task NamesNowhere(string api)
    {
        var listed = await ListAsync(nadia);
        Assert.DoesNotContain(api, listed.Apis.Select(one => one.Api).Concat(listed.Deleted.Select(one => one.Api)).Concat(listed.Decisions.Select(one => one.Api)));
    }

    [Then(@"^(\S+) appartient à (\S+)$")]
    public async Task Belongs(string api, string space) =>
        Assert.Equal(ApiOwner.Of([new TeamSpaceId(space)]), (await Port<IKeptCatalogueGateway>().ReadAsync(Token))!.Entries.Named(new ApiName(api))!.Import.Owner);

    [Then(@"^Lumen Bank ne voit (?:plus api-legacy|aucune API)$")]
    public async Task PartnerSeesNothing() => Assert.Empty((await PartnerViewAsync(Port<IKeptPartnerCataloguesGateway>())).Catalogue.Apis);

    [Then(@"^Lumen Bank voit api-legacy$")]
    public async Task PartnerSees() => Assert.Equal(["api-legacy"], (await PartnerViewAsync(Port<IKeptPartnerCataloguesGateway>())).Catalogue.Apis.Select(api => api.Name.Value));

    [Then(@"^le document gardé de Lumen Bank contient toujours api-legacy$")]
    public async Task KeptForThePartner() => Assert.Equal(["api-legacy"], (await PartnerViewAsync(Port<IPartnerCatalogueStoreGateway>())).Catalogue.Apis.Select(api => api.Name.Value));

    [Then(@"^l'opération « (.+) » de (\S+) est toujours masquée aux partenaires$")]
    public async Task StillMasked(string operation, string api)
    {
        var content = Assert.Single((await PartnerViewAsync(Port<IKeptPartnerCataloguesGateway>())).Contents);
        Assert.Equal(api, content.Api.Value);
        Assert.Equal(OperationsServed.Where(served => served != operation), content.Contract.Operations.Select(shown => shown.Key));
    }

    [Then(@"^(personne ne la lit|chacun la lit|personne ne lit d'API) sans se connecter$")]
    public async Task ReadWithoutSigningIn(string who) => Assert.Equal(who == "chacun la lit" ? ["api-legacy"] : Array.Empty<string>(),
        ((await Port<IKeptPublicCatalogueGateway>().ReadAsync(Token))?.Apis ?? []).Select(api => api.Name));

    [Then(@"^le catalogue répond qu'il ne peut pas savoir ce qui est supprimé$")]
    public Task Unreadable() => Assert.ThrowsAsync<DeletedApisUnreadableException>(() => Shows("api-paiement", string.Empty));

    [Given(@"^le pipeline de (\S+) autorisé pour (\S+) et (\S+)$")]
    public async Task Trusted(string repository, string first, string second)
    {
        foreach (var api in new[] { first, second })
        {
            await PipelineJournal.RecordAsync(new RoleDecisionId(Guid.NewGuid()), held => held.Authorise(Access(api, repository),
                new PipelineGrant(new ForgeRepositoryId("101", "7"), new TeamSpaceId(Payments)), new RoleTrace("Claire", host.Clock.Now)), Token);
        }
    }

    [Given(@"^le pipeline de (\S+) révoqué pour (\S+)$")]
    public Task NoLongerTrusted(string repository, string api) =>
        PipelineJournal.RecordAsync(new RoleDecisionId(Guid.NewGuid()), held => held.Revoke(Access(api, repository), new RoleTrace("Claire", host.Clock.Now)), Token);

    [Given(@"^(?:que )?acme/paiements-sdk est le dépôt SDK de (\S+)$")]
    public void HoldsTheSdk(string api) => host.Sdks.Add(api);

    [Then(@"^le pipeline de (\S+) lit le contrat de (\S+)$")]
    public async Task PipelineReads(string repository, string api) => Assert.Contains($"title: {api}", (await PipelineReadsAsync(repository, api)).Content, StringComparison.Ordinal);

    [Then(@"^le pipeline de (\S+) est refusé pour (\S+) comme pour (\S+)$")]
    public async Task PipelineRefused(string repository, string api, string unknown)
    {
        host.AskedOfGitHub.Clear();
        await SameRefusalAsync<PipelineNotTrustedException>(api, unknown, name => PipelineReadsAsync(repository, name));
        Assert.Empty(host.AskedOfGitHub);
    }

    [Then(@"^la liste des pipelines de l'instance montre « (.+) »$")]
    public async Task ListsPipelines(string expected)
    {
        var listed = await new ListTrustedPipelinesUseCase(Port<ITrustedPipelinesGateway>(), Port<IPipelineSources>(), SignedIn, nadia).HandleAsync(Token);
        Assert.Equal(expected.Split(", "), listed.Pipelines.Select(pipeline => $"{pipeline.Api} · {pipeline.Repository}"));
        Assert.Equal(listed.Pipelines.Where(pipeline => !pipeline.Sdk).Select(pipeline => pipeline.Api), listed.Decisions.Select(decision => decision.Api).Order(StringComparer.Ordinal));
    }

    [Then(@"^les pipelines de (\S+) se lisent comme ceux de (\S+)$")]
    public async Task ReadsPipelinesAsUnknown(string api, string unknown)
    {
        foreach (var person in new[] { nadia, Claire })
        {
            var (known, none) = (await PipelinesOfAsync(person, api), await PipelinesOfAsync(person, unknown));
            Assert.Equal((none.Readable, none.Manageable, 0, 0), (known.Readable, known.Manageable, known.Pipelines.Count, known.Decisions.Count));
        }
    }

    [Then(@"^autoriser ou révoquer un pipeline de (\S+) est refusé comme pour (\S+)$")]
    public async Task DecidesAsUnknown(string api, string unknown)
    {
        var manager = SignedInUser.ManagerOf(Payments);
        await SameRefusalAsync<PipelineRepositoryNotBoundException>(api, unknown, name => AuthorisesAsync(nadia, name));
        await SameRefusalAsync<PipelinesReservedException>(api, unknown, name => AuthorisesAsync(manager, name));
        await SameRefusalAsync<PipelineNotAuthorisedException>(api, unknown, name => RevokesAsync(nadia, name));
        await SameRefusalAsync<PipelinesReservedException>(api, unknown, name => RevokesAsync(manager, name));
    }

    [Then(@"^aucun pipeline ne lit de contrat, faute de savoir ce qui est supprimé$")]
    public async Task NoPipelineReads()
    {
        foreach (var api in new[] { "api-legacy", "api-paiement", "api-inconnue" })
        {
            await Assert.ThrowsAsync<DeletedApisUnreadableException>(() => PipelineReadsAsync("acme/paiements-api", api));
        }
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static SignedInUser Claire { get; } = SignedInUser.MemberOf(Payments);

    private static DateTimeOffset At(string day) => DateTimeOffset.Parse(day + "T09:00:00Z", CultureInfo.InvariantCulture);

    private SignedInUser Of(string person) => person == "Nadia" ? nadia : Claire;

    private T Port<T>() where T : notnull => host.Port<T>();

    private IPipelineTrustJournalGateway PipelineJournal => Port<IPipelineTrustJournalGateway>();

    private Someone SignedIn => new(host.Clock.Now);

    private static PipelineAccess Access(string api, string repository) => new(new ApiName(api), new RepositoryName(Forge.GitHub, repository));

    private Task<PipelineContract> PipelineReadsAsync(string repository, string api) =>
        new ReadPipelineContractUseCase(Port<ITrustedPipelinesGateway>(), Port<IPipelineSources>(), Port<IPipelineContracts>())
            .HandleAsync(new ReadPipelineContractQuery(new ApiName(api), new WorkflowRun(new WorkflowRepository("101", repository), new WorkflowStart("refs/heads/main", "push"))), Token);

    private Task<TrustedPipelinesViewModel> PipelinesOfAsync(SignedInUser person, string api) =>
        new ReadApiPipelinesUseCase(Port<ITrustedPipelinesGateway>(), Port<IPipelineSources>(), SignedIn, person).HandleAsync(new ReadApiPipelinesQuery(new ApiName(api)), Token);

    private Task AuthorisesAsync(SignedInUser person, string api) => new AuthorisePipelineUseCase(PipelineJournal, Port<IPipelineSources>(), SignedIn, host.Clock, person)
        .HandleAsync(new AuthorisePipelineCommand(new RoleDecisionId(Guid.NewGuid()), Access(api, "acme/paiements-api")), Token);

    private Task RevokesAsync(SignedInUser person, string api) => new RevokePipelineUseCase(PipelineJournal, Port<IPipelineSources>(), SignedIn, host.Clock, person)
        .HandleAsync(new RevokePipelineCommand(new RoleDecisionId(Guid.NewGuid()), Access(api, "acme/paiements-api")), Token);

    /// <summary>The same refusal for both, but for the name asked for.</summary>
    private static async Task SameRefusalAsync<T>(string api, string unknown, Func<string, Task> asked) where T : Exception =>
        Assert.Equal((await Assert.ThrowsAsync<T>(() => asked(unknown))).Message.Replace(unknown, api, StringComparison.Ordinal), (await Assert.ThrowsAsync<T>(() => asked(api))).Message);

    private string[] SlugsOf(string read) =>
        read.StartsWith("ayant lu ", StringComparison.Ordinal) ? [.. read["ayant lu ".Length..].Split(", ").Select(company => host.Companies[company].Id.Value)] : [];

    private async Task VisibleAsync(string api, ApiVisibility visibility) => await Port<IApiVisibilityJournalGateway>().RecordAsync(new ApiName(api), new VisibilityDecisionId(Guid.NewGuid()),
        new VisibilityDecision(new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Claire", new TeamSpaceId(Payments)), host.Clock.Now)), Token);

    private async Task DeleteAsync(SignedInUser person, string api, string[] read) => refusal = await Record.ExceptionAsync(() =>
        new DeleteApiUseCase(Port<IApiDeletionJournalGateway>(), Port<IDeletableApisGateway>(), host.Clock, person)
            .HandleAsync(new DeleteApiCommand(new ApiDeletionDecisionId(Guid.NewGuid()), api, read, person == nadia ? "Nadia" : "Claire"), Token));

    private Task<DeletedApisViewModel> ListAsync(SignedInUser person) =>
        new ListDeletedApisUseCase(Port<IKeptApiDeletionsGateway>(), Port<IDeletableApisGateway>(), person).HandleAsync(new ListDeletedApisQuery(), Token);

    private Task<CatalogueSearchViewModel> FoundAsync(string text) => search.HandleAsync(new SearchCatalogueQuery(text), Token);

    private async Task<PartnerMock?> MockOfAsync(string api, string company) =>
        (await Port<IPartnerMockStoreGateway>().MocksOfAsync(host.Companies[company].Id, Token))?.Of(new ApiName(api));

    private async Task<PartnerView> PartnerViewAsync(IKeptPartnerCataloguesGateway views) => (await views.ReadAsync(host.Companies["Lumen Bank"].Id, Token))!;

    /// <summary>Whoever asks, signed in to the web page now; their rights are given apart.</summary>
    private sealed class Someone(DateTimeOffset now) : IPersonSignedIn
    {
        public PersonReading? Read() => new(new IdentifiedPerson(new PersonId("https://id.acme.example", "someone"), new PersonStanding("Someone", [])), now);
    }
}
