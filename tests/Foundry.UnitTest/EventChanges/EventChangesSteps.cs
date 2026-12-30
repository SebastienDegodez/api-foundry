// Bindings of event-changes.feature: the comparison of a proposed version of an Events API at the use-case level (FR-301,
// FR-303, FR-304, NFR-03). A pass of the projection (ProjectCatalogueUseCase) reads the APIs Microcks holds, the pull requests
// open on the bound repositories, and compares the AsyncAPI contracts of tests/Resources/reference/event-changes/ through the
// real shape reader and diff.classifier v1, as for a REST API; NotifyConsumerTeamsUseCase then tells the subscribed teams.
// Karim reads the « Changements » page, the catalogue and the notices; orders-team reviews its guide. Microcks, the bindings, the
// forge and the store are the in-memory doubles of ProposedVersionSources; the subscriptions and notices are kept in files.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.MigrationGuides;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

namespace Foundry.UnitTest.EventChanges;

[Binding]
[Scope(Tag = "event-changes")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class EventChangesSteps : IDisposable
{
    private const string Api = "orders-events";
    private const string Owner = "orders-team";

    private static readonly RepositoryName Repository = new(Forge.GitHub, "acme/orders-contracts");
    private static readonly StalenessThreshold Threshold = new(TimeSpan.FromDays(7));

    // What a step says a proposed version changes: the reference contract that changes exactly that.
    private static readonly Dictionary<string, string> Proposals = new()
    {
        ["amount est retiré d'OrderCreated"] = "amount-removed",
        ["currency, facultatif, est ajouté à OrderCreated"] = "currency-added",
        ["reason devient obligatoire dans CancelOrder"] = "reason-required",
        ["reason devient obligatoire dans OrderCancelled"] = "reason-always-sent",
        ["le canal orders/legacy est retiré"] = "legacy-removed",
        ["le contrat est réécrit en AsyncAPI 3"] = "asyncapi-3",
        ["le contenu Avro d'OrderCreated change"] = "avro",
        ["OrderCreated devient order.created"] = "created-renamed",
        ["ce canal sans opération est retiré"] = "unused-removed",
        ["ce schéma Avro partagé change"] = "avro-shared",
        ["ce schéma Avro partagé reste le même"] = "avro-shared-same",
        ["le contenu d'OrderCreated se déplie sans fin"] = "endless",
    };

    private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-event-changes-teams-");
    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-event-changes-decisions-");
    private readonly ProposedVersionSources sources = new();
    private readonly PassTime clock = new();
    private readonly KeptReviews reviews = new();
    private readonly NoKeptOperations operations = new();
    private string held = string.Empty;
    private ApiChangesViewModel? opened;

    public void Dispose()
    {
        teamSpaces.Delete(recursive: true);
        decisions.Delete(recursive: true);
    }

    [Given(@"^orders-events v1\.4\.0, API d'événements d'orders-team, importée dans Microcks$")]
    public void TheApiInForce()
    {
        sources.Bind(new TeamBinding(new TeamSpaceId(Owner), new RepositoryScope(Forge.GitHub, Repository.Value)));
        sources.ImportWithoutContract(new ImportedApi(ApiIdentity.Of(Api, "1.4.0"), [Repository], []) { Protocol = ImportedApiProtocol.Events, ImportedAt = clock.Now.AddDays(-8) });
        held = Reference("1.4.0");
    }

    [Given(@"^orders-events v1\.4\.0 dont le contenu d'OrderCreated est écrit en Avro$")]
    public void TheApiInForceInAvro() => held = Reference("1.4.0-avro");

    [Given(@"^orders-events v1\.4\.0 dont le contenu Avro d'OrderCreated renvoie à un schéma partagé$")]
    public void TheApiInForceInSharedAvro() => held = Reference("1.4.0-avro-shared");

    [Given(@"^orders-events v1\.4\.0 dont aucune opération n'utilise le canal orders/legacy$")]
    public void TheApiInForceWithAnUnusedChannel() => held = Reference("1.4.0-legacy-unused");

    [Given(@"^checkout-team abonnée à toute l'API orders-events$")]
    public Task SubscribedToTheWholeApi() => SubscribeAsync("checkout-team", null);

    [Given(@"^(\S+) abonnée à ((?:SUBSCRIBE|PUBLISH) \S+) d'orders-events$")]
    public Task SubscribedToAChannel(string team, string operation) => SubscribeAsync(team, operation);

    [Given(@"^une PR qui propose orders-events v(\S+), où (.+)$")]
    [When(@"^une PR propose orders-events v(\S+), où (.+)$")]
    public async Task APullRequestProposes(string version, string change)
    {
        sources.Open(Repository, 7, "a1b2c3d", "orders-events.yaml", Reference(version + "-" + Proposals[change]));
        await PassAsync();
    }

    [When(@"^Karim ouvre la page « Changements » d'orders-events$")]
    public async Task KarimOpensTheChangesPage() => opened = await PageAsync();

    [When(@"^orders-team publie le guide « (.+) » pour amount retiré d'OrderCreated$")]
    public async Task TheOwnerPublishesTheGuide(string explanation)
    {
        var owner = SignedInUser.MemberOf(Owner);
        var review = await new ReviewMigrationGuidesUseCase(sources, operations, reviews, owner).HandleAsync(new ReviewMigrationGuidesQuery(new ApiName(Api)), Token);
        var guide = Assert.Single(review.Guides);
        Assert.Null(guide.Calls);
        await new AcceptMigrationGuideUseCase(sources, operations, reviews, clock, owner)
            .HandleAsync(new AcceptMigrationGuideCommand(new ApiName(Api), new MigrationGuideId(guide.Id), new GuideExplanation(explanation)), Token);
    }

    [Then(@"^la page montre ces changements :$")]
    public void ThePageShowsTheseChanges(DataTable expected) =>
        Assert.Equal(
            expected.Rows.Select(row => (row["canal"], row["sens"], row["message"], row["changement"], row["classement"])),
            Comparison().Operations.SelectMany(operation => operation.Changes.Select(change => (
                operation.Channel!.Address, Direction(operation.Channel), change.Location is [var message, ..] ? message : string.Empty, Described(change), Verdict(change)))));

    [Then(@"^au catalogue, la carte d'orders-events porte « changement cassant »$")]
    public async Task TheCardTellsTheBreak() => Assert.True((await CardAsync()).Breaking);

    [Then(@"^au catalogue, la carte d'orders-events ne porte pas « changement cassant »$")]
    public async Task TheCardTellsNoBreak() => Assert.False((await CardAsync()).Breaking);

    [Then(@"^sous « (.+) », la page montre le guide « (.+) », relu par (\S+)$")]
    public void ThePageShowsTheGuide(string change, string explanation, string team)
    {
        var guided = Assert.Single(Comparison().Operations.SelectMany(operation => operation.Changes), shown => Described(shown) == change);
        Assert.Equal((true, explanation, team), (guided.Guide!.Published, guided.Guide.Explanation, guided.Guide.ReviewedBy));
    }

    [Then(@"^l'espace de (\S+) montre l'avis d'orders-events v(\S+) → v(\S+) sur (.+)$")]
    public async Task TheTeamSpaceShowsTheNotice(string team, string current, string proposed, string operation)
    {
        var notice = Assert.Single((await NoticesAsync(team)).Notices);
        Assert.Equal((Api, current, proposed), (notice.Api, notice.CurrentVersion, notice.ProposedVersion));
        var noticed = Assert.Single(notice.Operations);
        Assert.Equal((operation, team), (noticed.Operation, noticed.SubscribedTeam));
    }

    [Then(@"^(\S+) ne reçoit aucun avis$")]
    public async Task TheTeamReceivesNoNotice(string team) => Assert.Empty((await NoticesAsync(team)).Notices);

    [Then(@"^la page n'annonce aucun changement$")]
    public void ThePageAnnouncesNoChange()
    {
        Assert.True(opened!.Events);
        Assert.All(opened.Comparisons, comparison => Assert.False(comparison.Unavailable));
        Assert.Empty(opened.Comparisons.SelectMany(comparison => comparison.Operations));
    }

    [Then(@"^la page dit que Foundry n'a pas comparé le contenu Avro d'OrderCreated sur orders/created$")]
    public void ThePageSaysWhatWasNotCompared()
    {
        var place = Assert.Single(Comparison().NotCompared.Places);
        Assert.Equal(("orders/created", "envoyé par l'API"), (place.Channel!.Address, Direction(place.Channel)));
        Assert.Equal(["OrderCreated", "payload"], place.Location);
        Assert.Equal(("format", "Avro"), (place.Kind, place.Value));
    }

    [Then(@"^la page ne dit d'aucune partie qu'elle n'a pas été comparée$")]
    public void ThePageSaysEverythingWasCompared() => Assert.Empty(Comparison().NotCompared.Places);

    [Then(@"^la page dit que Foundry n'a pas pu classer les changements$")]
    public void ThePageSaysItCouldNotCompare() => Assert.True(Comparison().Unavailable);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task PassAsync()
    {
        await ProposedEventPass.Over(sources, new ContractShapesByKind(new YamlContractShapes(), new EventContractShapes()), new HeldEvents(() => held), clock)
            .HandleAsync(new ProjectCatalogueCommand(PassId.New()), Token);
        await new NotifyConsumerTeamsUseCase(sources, operations, new TeamContextConsumerTeams(
                new TeamSpaceServices(new FileSystemTeamServices(teamSpaces.FullName)), new TeamSpaceSubscriptions(Subscriptions())), Notices())
            .HandleAsync(new NotifyConsumerTeamsCommand(PassId.New()), Token);
    }

    private Task<ApiChangesViewModel> PageAsync() =>
        new ReadApiChangesUseCase(sources, operations, reviews, new CatalogueFreshness(Threshold, clock), SignedInUser.MemberOf("checkout-team"))
            .HandleAsync(new ReadApiChangesQuery(new ApiName(Api)), Token);

    private async Task<CatalogueApiViewModel> CardAsync() =>
        Assert.Single((await new ReadCatalogueUseCase(sources, operations, Threshold, clock, SignedInUser.MemberOf())
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), Token)).Apis);

    private Task SubscribeAsync(string team, string? operation) =>
        new DeclareSubscriptionUseCase(Subscriptions(), clock, SignedInUser.MemberOf(team))
            .HandleAsync(new DeclareSubscriptionCommand(new TeamSpaceId(team), SubscriptionSubject.Named(Api, operation)!), Token);

    private Task<ConsumerNoticesViewModel> NoticesAsync(string team) =>
        new ReadConsumerNoticesUseCase(Notices(), Contributor.OfTheTeam).HandleAsync(new ReadConsumerNoticesQuery(new TeamSpaceId(team)), Token);

    private FileSystemTeamSubscriptions Subscriptions() => new(teamSpaces.FullName);

    private FileConsumerNotices Notices() => new(decisions.FullName);

    private VersionComparisonViewModel Comparison() => Assert.Single(opened!.Comparisons);

    private static string Direction(ChannelSideViewModel channel) => channel.Direction switch
    {
        "sends" => "envoyé par l'API",
        "receives" => "reçu par l'API",
        _ => "non dit",
    };

    private static string Verdict(ApiChangeViewModel change) => change.Verdict switch
    {
        "breaking" => "cassant",
        "risky" => "risqué",
        _ => change.Verdict,
    };

    private static string Described(ApiChangeViewModel change) => (change.Kind, change.Sign) switch
    {
        ("channel", "removed") => "canal retiré",
        ("message", "removed") => "message retiré",
        ("message", "added") => "message ajouté",
        ("property", "removed") => $"champ {change.Location[^1]} retiré",
        ("property", "added") => $"champ {change.Location[^1]} ajouté",
        ("required", "added") => $"champ {change.Location[^1]} devenu obligatoire",
        _ => $"{change.Kind} {change.Sign}",
    };

    private static string Reference(string version) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "EventChanges", "reference", $"{Api}-{version}.yaml"));
}
