using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
// Bindings of catalogue-protocols.feature: the Events (AsyncAPI), GraphQL and gRPC APIs of the catalogue at the use-case level
// (EP-001-S16, FR-101, FR-102). A pass of the projection (ProjectCatalogueUseCase) reads the APIs Microcks serves with
// their protocol and owner, through the real API ownership rule (OwnedApis, TeamSpaceRepositoryOwners), and keeps
// the catalogue, at the clock of the verification the scenario names; Karim reads it (ReadCatalogueUseCase) under the
// filter he chose. Microcks, the bindings and the store are the in-memory doubles of CatalogueSources. The filtered read
// (AC-03) starts from a catalogue the last pass kept, seeded in the store. A card is read back as the page writes it:
// « name · protocol · owner · version, vu le <date of the last verification> », the protocol under its label on the page
// (REST, Événements, GraphQL, gRPC). The values no step states (the repositories of the importers, the import dates, the
// owners of the APIs of the filtered read) are the neutral constants below, read by no assertion. Dates in UTC.
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Reqnroll;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-protocols")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class CatalogueProtocolSteps
{
    private const string Common = "API commune";
    private const string Unknown = "propriétaire inconnu";

    /// <summary>The importer of a common API reads a repository no administrator bound.</summary>
    private const string UnboundRepository = "acme/shared-contracts";

    /// <summary>The importer that lost its link reads a repository bound to a team, whose last import failed.</summary>
    private const string UnlinkedRepository = "acme/stock-legacy";

    private const string UnlinkedRepositoryTeam = "warehouse-team";

    /// <summary>When Microcks imported each API: before any verification of the scenarios.</summary>
    private static readonly DateTimeOffset ImportedAt = new(2026, 12, 9, 9, 0, 0, TimeSpan.Zero);

    /// <summary>The labels of the protocols on the page, by the name the catalogue gives each protocol.</summary>
    private static readonly Dictionary<string, string> Labels = new(StringComparer.Ordinal)
    {
        [ApiProtocol.Rest.Name] = "REST",
        [ApiProtocol.Events.Name] = "Événements",
        [ApiProtocol.GraphQl.Name] = "GraphQL",
        [ApiProtocol.Grpc.Name] = "gRPC",
    };

    private static readonly Dictionary<string, ImportedApiProtocol> Served = new(StringComparer.Ordinal)
    {
        ["Événements"] = ImportedApiProtocol.Events,
        ["GraphQL"] = ImportedApiProtocol.GraphQl,
        ["gRPC"] = ImportedApiProtocol.Grpc,
    };

    private readonly CatalogueSources sources = new();
    private readonly InstanceClock clock = new();
    private CatalogueViewModel? opened;

    [Given(@"^(\S+) v(\S+), service (Événements|GraphQL|gRPC) de (\S+), a été importée$")]
    public void AnApiOfATeamImported(string name, string version, string protocol, string team)
    {
        var repository = "acme/" + team + "-contracts";
        Bind(repository, team);
        sources.ImportApi(new ImportedApi(ApiIdentity.Of(name, version), [Repository(repository)], []) { ImportedAt = ImportedAt, Protocol = Served[protocol] });
    }

    [Given(@"^(\S+) v(\S+), service (Événements|GraphQL|gRPC) importé par un importeur commun$")]
    public void AnApiOfACommonImporterImported(string name, string version, string protocol) =>
        sources.ImportApi(new ImportedApi(ApiIdentity.Of(name, version), [Repository(UnboundRepository)], []) { ImportedAt = ImportedAt, Protocol = Served[protocol] });

    [Given(@"^(\S+) v(\S+), service (Événements|GraphQL|gRPC) importé par un importeur qui a perdu son lien à l'API$")]
    public void AnApiOfAnUnlinkedImporterImported(string name, string version, string protocol)
    {
        Bind(UnlinkedRepository, UnlinkedRepositoryTeam);
        sources.ImportApi(new ImportedApi(ApiIdentity.Of(name, version), [], [], [Repository(UnlinkedRepository)]) { ImportedAt = ImportedAt, Protocol = Served[protocol] });
    }

    /// <summary>Breaking divergences counted in the traffic of these two APIs, checked before the pass.</summary>
    [Given(@"^(\d+) écarts cassants ont été comptés dans le trafic de (\S+) v(\S+) et de (\S+) v(\S+)$")]
    public void BreakingDivergencesWereCounted(int breaking, string first, string firstVersion, string second, string secondVersion)
    {
        sources.Count(new CountedApiDivergences(ApiIdentity.Of(first, firstVersion), breaking, 0, 0, ImportedAt));
        sources.Count(new CountedApiDivergences(ApiIdentity.Of(second, secondVersion), breaking, 0, 0, ImportedAt));
    }

    /// <summary>A pass of the projection at that moment: the date of the last verification of the catalogue.</summary>
    [Given(@"^le catalogue a été vérifié le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task TheCatalogueWasVerifiedAt(string day, string time)
    {
        clock.Now = At(day, time);
        await Project().HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    /// <summary>The catalogue the last pass kept: these three APIs, each served with its protocol.</summary>
    [Given(@"^le catalogue compte exactement trois API : (\S+) \(([^)]+)\), (\S+) \(([^)]+)\) et (\S+) \(([^)]+)\)$")]
    public async Task TheCatalogueHoldsExactlyThreeApis(string first, string firstProtocol, string second, string secondProtocol, string third, string thirdProtocol) =>
        await sources.WriteAsync(InternalCatalogue.Of([Entry(first, firstProtocol), Entry(second, secondProtocol), Entry(third, thirdProtocol)], clock.Now), TestContext.Current.CancellationToken);

    /// <summary>The catalogue the last pass kept: this API alone.</summary>
    [Given(@"^le catalogue ne compte que (\S+) \(([^)]+)\)$")]
    public async Task TheCatalogueHoldsOnly(string name, string protocol)
    {
        await sources.WriteAsync(InternalCatalogue.Of([Entry(name, protocol)], clock.Now), TestContext.Current.CancellationToken);
    }
    [When(@"^Karim ouvre le catalogue$")]
    public async Task KarimOpensTheCatalogue()
    {
        opened = (await Read(null));
    }

    [When(@"^Karim filtre le catalogue sur le protocole « ([^»]+) »$")]
    public async Task KarimFiltersOnTheProtocol(string label)
    {
        opened = (await Read(ProtocolLabelled(label)));
    }

    [Then(@"^(\S+) est listée : « ([^»]+) »$")]
    public void TheApiIsListedAs(string name, string card)
    {
        Assert.Matches(CardLine(), card);
        Assert.Equal(card, Card(Assert.Single(Opened().Apis, api => api.Api.Name.Value == name)));
    }

    [Then(@"^la mention « API commune » n'apparaît pas pour (\S+)$")]
    public void TheCommonMentionIsNotShownFor(string name)
    {
        var api = Assert.Single(Opened().Apis, listed => listed.Api.Name.Value == name);
        Assert.DoesNotContain(Common, Card(api), StringComparison.Ordinal);
        Assert.False(api.Owner.IsCommon());
    }

    [Then(@"^le filtre propose « ([^»]+) », « ([^»]+) », « ([^»]+) » et « ([^»]+) »$")]
    public void TheFilterOffers(string first, string second, string third, string fourth) =>
        Assert.Equal([first, second, third, fourth], Opened().Protocols.Select(protocol => Label(protocol.Name)));

    [Then(@"^seule (\S+) reste affichée$")]
    public void OnlyThisApiStaysShown(string name) => Assert.Equal([name], Opened().Apis.Select(api => api.Api.Name.Value));

    [Then(@"^les cartes de (\S+) et de (\S+) ne montrent aucun audit$")]
    public void TheCardsShowNoAudit(string first, string second) =>
        Assert.All([first, second], name =>
            Assert.Equal(new CatalogueAuditViewModel(null, null, null, null), Assert.Single(Opened().Apis, api => api.Api.Name.Value == name).Audit));

    [Then(@"^les cartes de (\S+) et de (\S+) ne montrent aucun écart contrat / trafic$")]
    public void TheCardsShowNoDivergence(string first, string second) =>
        Assert.All([first, second], name =>
            Assert.Equal(CatalogueDivergencesViewModel.NotObserved, Assert.Single(Opened().Apis, api => api.Api.Name.Value == name).Divergences));

    [Then(@"^la carte de (\S+) ne montre ni audit ni écart contrat / trafic$")]
    public void TheCardShowsNeither(string name)
    {
        TheCardsShowNoAudit(name, name);
        TheCardsShowNoDivergence(name, name);
    }

    private ProjectCatalogueUseCase Project()
    {
        var shapes = new YamlContractShapes();
        var audits = new ImportedContractAudits(
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)));
        return new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(audits),
                sources),
            sources,
            clock,
            NoProposedApis.Instance);
    }

    private async Task<CatalogueViewModel> Read(ApiProtocol? protocol) =>
        await new ReadCatalogueUseCase(sources, sources, new StalenessThreshold(TimeSpan.FromDays(7)), clock, SignedInUser.MemberOf()).HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, protocol), TestContext.Current.CancellationToken);

    private CatalogueViewModel Opened() => opened ?? throw new InvalidOperationException("Karim has not opened the catalogue");

    /// <summary>The card of an API as the page writes it, dated by the last verification of the catalogue.</summary>
    private string Card(CatalogueApiViewModel api) =>
        $"{api.Api.Name.Value} · {Label(api.Protocol)} · {Owner(api.Owner)} · v{api.Api.Version.Value}, vu le {Verified(Opened().VerifiedAt)}";

    /// <summary>An API the last pass kept, owned by no team (the owner is read by no assertion of the filtered read).</summary>
    private static CatalogueEntry Entry(string name, string label) =>
        new(new ServedApi(ApiIdentity.Of(name, "1.0.0"), ProtocolLabelled(label)), new ApiImport(ApiOwner.Common(), new ImportDate(ImportedAt)));

    private static ApiProtocol ProtocolLabelled(string label) =>
        new(Labels.FirstOrDefault(known => known.Value == label).Key ?? throw new ArgumentException("no protocol is labelled " + label, nameof(label)));

    /// <summary>The label of a protocol on the page; the name itself for a protocol the page has no label for.</summary>
    private static string Label(string protocol) => Labels.GetValueOrDefault(protocol, protocol);

    private void Bind(string repository, string team) =>
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, repository)));

    private static RepositoryName Repository(string named) => new(Forge.GitHub, named);

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static string Verified(DateTimeOffset? at) =>
        at is { } date ? date.ToUniversalTime().ToString("yyyy-MM-dd 'à' HH:mm", CultureInfo.InvariantCulture) : "jamais vérifié";

    private static string Owner(ApiOwner owner) =>
        owner.IsUnknown() ? Unknown : owner.IsCommon() ? Common : string.Join(',', owner.Teams.Select(team => team.Value));

    [GeneratedRegex(@"^\S+ · [^·]+ · [^·]+ · v\S+, vu le \d{4}-\d{2}-\d{2} à \d{2}:\d{2}$")]
    private static partial Regex CardLine();
}
