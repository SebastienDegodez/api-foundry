using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

// Bindings of contract-download.feature (P1.3) at the use-case level: Karim downloads the contract (DownloadContractUseCase), opens the
// page of the API (ReadApiOperationUseCase) and reads its Markdown (ReadCatalogueUseCase, then WriteApiContextUseCase). The catalogue is
// the one the last pass kept, in memory; Microcks holds the texts of the table, and the pass described the contracts it holds.
namespace Foundry.UnitTest.DownloadedContracts;

[Binding]
[Scope(Tag = "contract-download")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ContractDownloadSteps : IKeptCatalogueGateway, IKeptApiOperationsGateway, IApiContractTextsGateway, IEventContractTextsGateway
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 28, 6, 0, 0, TimeSpan.Zero);
    private static readonly CatalogueFreshness Freshness = new(new StalenessThreshold(TimeSpan.FromDays(7)), new InstanceClock { Now = Pass });
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout");

    private readonly List<CatalogueEntry> entries = [];
    private readonly Dictionary<ApiIdentity, string> texts = [];
    private readonly HashSet<ApiIdentity> onlyProposed = [];
    private readonly Dictionary<ApiName, VisibilityDecisions> visibilities = [];
    private DownloadedContract? file;
    private Exception? refusal;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Given(@"^le catalogue de la dernière passe, vu par Karim, de checkout :$")]
    public void TheCatalogue(Table table)
    {
        foreach (var row in table.Rows)
        {
            Hold(ApiIdentity.Of(row["API"], row["version"]), new ApiProtocol(row["protocole"]), row["équipe"], row["contrat importé"]);
        }
    }

    [Given(@"^(\S+), de (\S+), qui n'a qu'un contrat proposé$")]
    public void OnlyAProposedContract(string api, string team) => entries.Add(CatalogueEntry.WithoutContract(
        new ServedApi(ApiIdentity.Of(api, "0.1.0"), ApiProtocol.Rest),
        ApiOwner.Of([new TeamSpaceId(team)]),
        new ContractProposal(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(Pass, null)), new ProposedShape([]))));

    [Given(@"^(\S+) privée à (\S+)$")]
    public void PrivateTo(string api, string team) => visibilities[new ApiName(api)] = VisibilityDecisions.Of([new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Claire", new TeamSpaceId(team)), Pass))]);

    [Given(@"^Microcks n'a plus de contrat pour (\S+)$")]
    public void MicrocksLostTheContract(string api)
    {
        foreach (var lost in texts.Keys.Where(held => held.Name.Value == api).ToList())
        {
            texts.Remove(lost);
        }
    }

    [Given(@"^(\S+) (\d\S+), servie par Microcks et seulement proposée par une pull request$")]
    public void ServedForAPullRequest(string api, string version)
    {
        var proposed = ApiIdentity.Of(api, version);
        entries.RemoveAll(entry => entry.Api.Identity.Name == proposed.Name);
        Hold(proposed, ApiProtocol.Rest, "payments-team", "openapi: 3.0.3 # " + version);
        onlyProposed.Add(proposed);
    }

    [When(@"^Karim télécharge le contrat d'(\S+)$")]
    public Task KarimDownloads(string api) => DownloadAsync(api, Karim);

    [When(@"^Léa, de Lumen Bank, télécharge le contrat d'(\S+)$")]
    public Task LeaDownloads(string api) => DownloadAsync(api, PartnerUser.Of("lumen-bank"));

    [Then(@"^il reçoit « (.+) », en (YAML|JSON), identique au texte importé par Microcks$")]
    public void HeReceives(string name, string format)
    {
        Assert.Null(refusal);
        Assert.NotNull(file);
        Assert.Equal((name, format == "JSON"), (file.Name, file.Json));
        Assert.Equal(texts.Single(held => name.StartsWith($"{held.Key.Name.Value}-{held.Key.Version.Value}.", StringComparison.Ordinal)).Value, file.Text);
    }

    [Then(@"^la page d'(\S+) et son Markdown proposent de le télécharger$")]
    public async Task ThePageOffersIt(string api)
    {
        var page = await PageOf(api);
        Assert.True(page.Downloadable);
        Assert.Contains($"## Contrat en vigueur\n\n[Télécharger le contrat](/api/portal/apis/{api}/contract)\n", await MarkdownOf(page), StringComparison.Ordinal);
    }

    [Then(@"^la page d'(\S+) et son Markdown ne proposent pas de le télécharger$")]
    public async Task ThePageDoesNotOfferIt(string api)
    {
        var page = await PageOf(api);
        Assert.False(page.Downloadable);
        Assert.DoesNotContain("/contract", await MarkdownOf(page), StringComparison.Ordinal);
    }

    [Then(@"^il lit que son contrat est seulement proposé$")]
    public void OnlyProposed() => Assert.IsType<ContractOnlyProposedException>(refusal);

    [Then(@"^il lit qu'aucune équipe ne possède l'API$")]
    public void OwnedByNobody() => Assert.IsType<ApiWithoutOwnerException>(refusal);

    [Then(@"^elle est refusée$")]
    public void ThePartnerIsRefused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then(@"^il lit que le contrat ne peut pas être lu$")]
    public void Unreadable() => Assert.IsType<CatalogueContractUnavailableException>(refusal);

    [Then(@"^il reçoit la même réponse que pour une API qui n'existe pas$")]
    public async Task AsForAnUnknownApi()
    {
        var hidden = Assert.IsType<ApiNotInCatalogueException>(refusal);
        await KarimDownloads("acme-inexistante");
        Assert.Equal(Assert.IsType<ApiNotInCatalogueException>(refusal).Message, hidden.Message);
    }

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) =>
        Task.FromResult<InternalCatalogue?>(InternalCatalogue.Of(CatalogueEntries.MostRecentOf(entries), new CataloguePass(
            new CatalogueTimeline(Pass, VersionsInForce.Of(texts.Keys.Except(onlyProposed), onlyProposed)), ProposedVersions.Of(VersionComparisons.None))));

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of(visibilities));

    Task<CatalogueOperationDescription?> IKeptApiOperationsGateway.ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult(texts.ContainsKey(api) ? new CatalogueOperationDescription([]) { EventContractHeld = Events(api) } : null);

    Task<OperationsTraffic?> IKeptApiOperationsGateway.TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<OperationsTraffic?>(null);

    Task<IReadOnlyList<ImportedExampleRequest>> IKeptApiOperationsGateway.ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

    Task<IReadOnlyList<CatalogueAnswer>> IKeptApiOperationsGateway.AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);

    ValueTask<ImportedContractText?> IApiContractTextsGateway.TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Events(api) ? throw new InvalidOperationException("an OpenAPI text is asked of an Events API") : Imported(api);

    ValueTask<ImportedContractText?> IEventContractTextsGateway.EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Events(api) ? Imported(api) : throw new InvalidOperationException("an AsyncAPI text is asked of a REST API");

    ValueTask<CatalogueOperationDescription?> IApiContractTextsGateway.OperationsAsync(string content, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("a download describes nothing");

    ValueTask<CatalogueOperationDescription?> IApiContractTextsGateway.EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("a download describes nothing");

    private bool Events(ApiIdentity api) => entries.Exists(entry => entry.Api.Identity == api && entry.Api.ServesEvents());

    private ValueTask<ImportedContractText?> Imported(ApiIdentity api) =>
        ValueTask.FromResult(texts.TryGetValue(api, out var text) ? new ImportedContractText("imported-from-a-repository", text) : null);

    private void Hold(ApiIdentity api, ApiProtocol protocol, string team, string text)
    {
        var owner = team.Length == 0 ? ApiOwner.Common() : ApiOwner.Of([new TeamSpaceId(team)]);
        entries.Add(new CatalogueEntry(new ServedApi(api, protocol), new ApiImport(owner, new ImportDate(Pass))));
        texts[api] = text;
    }

    private async Task DownloadAsync(string api, IUserAuthorization person) => refusal = await Record.ExceptionAsync(async () =>
        file = await new DownloadContractUseCase(this, this, this, new NoOtherContractTexts(), person).HandleAsync(new DownloadContractQuery(new ApiName(api)), Token));

    private Task<ApiOperationViewModel> PageOf(string api) =>
        new ReadApiOperationUseCase(this, this, Freshness, null, Karim).HandleAsync(new ReadApiOperationQuery(new ApiName(api), null), Token);

    private async Task<string> MarkdownOf(ApiOperationViewModel page)
    {
        var catalogue = await new ReadCatalogueUseCase(this, this, Freshness.Threshold, Freshness.Clock, Karim)
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), Token);
        return new WriteApiContextUseCase(new MessagesOperationContextWording()).Handle(new WriteApiContextQuery(catalogue, page, Language.French));
    }
}
