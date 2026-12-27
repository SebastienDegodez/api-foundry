// Bindings of api-discovery.feature: what a person discovers of the catalogue from the command line (FR-501), at the
// use-case level. DiscoverApisUseCase and ListCallableOperationsUseCase read a double of the instance, which answers as
// Foundry does: the catalogue and the page of an API read by their own use cases, with the rights of Karim, in the document
// the last pass kept, the private APIs hidden by the rule of the domain. The contract of acme-payments is the one of
// tests/Resources/reference/foundry-call, read by the real reader of contracts. The instance read over HTTP, the text and
// the documents the command line prints are proven by Foundry.IntegrationTest (Cli/DiscoveryTests).
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "api-discovery")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ApiDiscoverySteps
{
    private readonly List<CatalogueEntry> entries = [];
    private readonly HashSet<ApiName> privates = [];
    private readonly Dictionary<ApiName, DiscoveredScoreViewModel> scores = [];
    private DateTimeOffset readAt;
    private SignedInUser karim = SignedInUser.MemberOf();
    private DiscoveredApisViewModel? discovered;
    private CallableOperationsViewModel? listed;
    private Exception? refusal;

    [Given(@"^Karim est membre de (\S+) et de (\S+)$")]
    public void KarimBelongsTo(string first, string second) => karim = SignedInUser.MemberOf(first, second);

    [Given(@"^le catalogue lu le (\S+) à (\S+) contient ces API :$")]
    public void TheCatalogueHolds(string day, string time, DataTable apis)
    {
        readAt = At(day + " " + time);
        entries.AddRange(apis.Rows.Select(row => Entry(row["API"], row["version"], row["propriétaire"], At(row["importée le"]))
            .ObservedAs(TrafficDivergences.Of(new DivergenceCounts(Number(row["cassants"]), Number(row["non cassants"]), 0), At(row["vu le"])))));
    }

    [Given(@"^(\S+) v(\S+) de (\S+), privée à son équipe$")]
    public void APrivateApiOfAnotherTeam(string name, string version, string team)
    {
        entries.Add(Entry(name, version, team, readAt));
        privates.Add(new ApiName(name));
    }

    [Given(@"^le contrat de (\S+) est « (\S+) » à (\d+) % pour les agents et « (\S+) » à (\d+) % pour les humains$")]
    public void TheContractHasStatuses(string api, string agents, int agentsPercent, string humans, int humansPercent) =>
        scores[new ApiName(api)] = new(new(agentsPercent, agents, null), new(humansPercent, humans, null));

    [When(@"^Karim demande « ([^»]+) »$")]
    public async Task KarimAsksFor(string scope) =>
        discovered = await new DiscoverApisUseCase(new Instance(this), new Instance(this)).HandleAsync(new DiscoverApisQuery(scope switch
        {
            "Mes API" => CatalogueScopeChoice.Mine,
            "Sans propriétaire" => CatalogueScopeChoice.Common,
            _ => CatalogueScopeChoice.All,
        }), TestContext.Current.CancellationToken);

    [When(@"^Karim demande les opérations d'« (\S+) »$")]
    public async Task KarimAsksForTheOperationsOf(string api)
    {
        try
        {
            listed = await new ListCallableOperationsUseCase(new Instance(this)).HandleAsync(new ListCallableOperationsQuery(new ApiName(api)), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is ApiNotInCatalogueException or ApiWithoutOwnerException)
        {
            refusal = refused;
        }
    }

    [Then(@"^il reçoit exactement ces API :$")]
    public void HeReceivesExactly(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => (row["API"], row["version"], row["équipe"], row["écarts"], At(row["vu le"]))),
        discovered!.Apis.Select(api => (api.Api.Name.Value, api.Api.Version.Value, string.Join(", ", api.Facts.Owner.Teams.Select(team => team.Value)), Written(api.Divergences!), api.Divergences!.CheckedAt)));

    [Then(@"^il reçoit seulement (\S+) v(\S+), (\S+), importée le (\S+ \S+), sans équipe ni écarts$")]
    public void HeReceivesOnly(string name, string version, string protocol, string importedAt)
    {
        var api = Assert.Single(discovered!.Apis);
        Assert.Equal((ApiIdentity.Of(name, version), new ApiProtocol(protocol), At(importedAt)), (api.Api, api.Facts.Protocol, api.ImportedAt!.Value));
        Assert.Empty(api.Facts.Owner.Teams);
        Assert.Null(api.Divergences);
    }

    [Then(@"^(\S+) porte « (\S+) » à (\d+) % pour les agents et « (\S+) » à (\d+) % pour les humains$")]
    public void TheApiCarries(string api, string agents, int agentsPercent, string humans, int humansPercent) => Assert.Equal(
        new DiscoveredScoreViewModel(new(agentsPercent, agents, null), new(humansPercent, humans, null)), Found(api).Score);

    [Then(@"^(\S+) ne porte aucun statut$")]
    public void TheApiCarriesNone(string api) => Assert.Null(Found(api).Score);

    [Then(@"^il reçoit ((?:[^\s,]+, )+[^\s,]+)$")]
    public void HeReceives(string names) => Assert.Equal((readAt, names), (discovered!.ReadAt, string.Join(", ", discovered.Apis.Select(api => api.Api.Name.Value))));

    [Then(@"^il reçoit (\d+) opérations, dans les groupes « (.+) », « (.+) » et « (.+) »$")]
    public void HeReceivesOperationsInGroups(int count, string first, string second, string third)
    {
        Assert.Null(refusal);
        Assert.Equal([first, second, third], listed!.Groups.Select(group => group.Name));
        Assert.Equal((count, new ApiVersion("2.3.0")), (listed.Groups.Sum(group => group.Operations.Count), listed.Version));
    }

    [Then(@"^le groupe « (.+) » porte « (\S+) \((.+)\) »$")]
    public void TheGroupHolds(string group, string operation, string arguments) => Assert.Equal(
        arguments,
        string.Join(", ", listed!.Groups.Single(found => found.Name == group).Operations.Single(found => found.Operation?.Text == operation).Arguments.Select(argument => argument.Spot.Name)));

    [Then(@"^sa demande est refusée : API inconnue$")]
    public void TheApiIsUnknown() => Assert.Equal((ApiNotInCatalogueException.Reason, null), (Assert.IsType<ApiNotInCatalogueException>(refusal).Message, listed));

    [Then(@"^sa demande est refusée : « (\S+) » n'a pas de propriétaire$")]
    public void TheApiHasNoOwner(string api) => Assert.Equal((new ApiName(api), null), (Assert.IsType<ApiWithoutOwnerException>(refusal).Api, listed));

    private DiscoveredApiViewModel Found(string api) => Assert.Single(discovered!.Apis, found => found.Api.Name.Value == api);

    private static string Written(DiscoveredDivergencesViewModel divergences) =>
        (divergences.Breaking + divergences.NonBreaking) + (divergences.Breaking > 0 ? " dont " + divergences.Breaking + " cassant" : string.Empty);

    private static CatalogueEntry Entry(string name, string version, string owner, DateTimeOffset importedAt) => new(
        new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest),
        new ApiImport(owner == "aucun" ? ApiOwner.Common() : ApiOwner.Of([new TeamSpaceId(owner)]), new ImportDate(importedAt)));

    private static int Number(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    private static DateTimeOffset At(string text) => DateTimeOffset.ParseExact(text, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>The Foundry instance, as Karim is served by it: what the last pass kept, read by the use cases of the portal.</summary>
    private sealed class Instance(ApiDiscoverySteps scenario) : IDiscoverableApisGateway, IDiscoverableScoresGateway, IOperationSignaturesGateway, IKeptCatalogueGateway, IKeptApiOperationsGateway
    {
        private static readonly StalenessThreshold Threshold = new(TimeSpan.FromDays(7));

        public async Task<DiscoveredApisViewModel> ServedAsync(CatalogueScopeChoice scope, CancellationToken cancellationToken)
        {
            var catalogue = await new ReadCatalogueUseCase(this, this, Threshold, TimeProvider.System, scenario.karim).HandleAsync(new ReadCatalogueQuery(scope, null), cancellationToken);
            return new DiscoveredApisViewModel(catalogue.VerifiedAt, [.. catalogue.Apis.Select(api => new DiscoveredApiViewModel(
                api.Api, new CataloguedApi(api.Owner, new ApiProtocol(api.Protocol)), api.ImportedAt,
                api.Divergences.CheckedAt is { } checkedAt ? new(api.Divergences.Breaking!.Value, api.Divergences.NonBreaking!.Value, api.Divergences.Accepted!.Value, checkedAt) : null))]);
        }

        public Task<IReadOnlyDictionary<ApiName, DiscoveredScoreViewModel>> ServedAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<ApiName, DiscoveredScoreViewModel>>(scenario.scores);

        public async Task<ServedSignatures> ServedAsync(ApiName api, CancellationToken cancellationToken)
        {
            var page = await new ReadApiOperationUseCase(this, this, new CatalogueFreshness(Threshold, TimeProvider.System), null, scenario.karim).HandleAsync(new ReadApiOperationQuery(api, null), cancellationToken);
            return new ServedSignatures(page.Api.Version, new CataloguedApi(page.Owner, new ApiProtocol(page.Protocol)), [.. page.Operations.Select(operation => new GroupedSignature(
                operation.Group,
                new OperationSignature(new OperationName(new OperationKey(operation.Key), new OperationId(operation.Operation)), new CallableFields(operation.Fields.Select(Field)))))]);
        }

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(InternalCatalogue.Of(scenario.entries, scenario.readAt));

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of(
            scenario.privates.Select(name => KeyValuePair.Create(name, Private))));

        private static VisibilityDecisions Private => VisibilityDecisions.Of([VisibilityDecisions.None.Decide(ApiVisibility.Private, new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), DateTimeOffset.UnixEpoch))!]);

        public async Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            var file = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "foundry-call", api.Name.Value + "-" + api.Version.Value + ".yaml");
            return File.Exists(file)
                ? new CatalogueOperationDescription([.. new ContractOperationsDescriptions(new YamlContractDescriptions()).Operations(await File.ReadAllTextAsync(file, cancellationToken))!.Operations.Select(Described)])
                : null;
        }

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<OperationsTraffic?>(null);

        public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

        public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);

        private static CatalogueOperation Described(DescribedOperation operation) => new(operation.Key, operation.Id, operation.Group, [.. operation.Fields.Select(field =>
            new CatalogueField(field.Name, field.Place, new(field.Type.Kind, field.Type.Items, null, null), field.Required, new([], null, null, null, null, null, null, null)))]);

        private static CallableField Field(OperationFieldViewModel field) => new(
            new CallableSpot(Enum.Parse<CallPlace>(field.Place, ignoreCase: true), field.Name),
            new CallableRule(field.Required, new CallableType(new CallableKind(null, null), new CallableValues([], new CallableRange(null, null)))));
    }
}
