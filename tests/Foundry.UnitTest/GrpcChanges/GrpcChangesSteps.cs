// Bindings of grpc-changes.feature: the comparison of a proposed version of a gRPC service at the use-case level (FR-301, FR-303,
// FR-304, NFR-03). A pass of the projection compares the .proto files of tests/Resources/reference/grpc-changes/, changed as the step says, through the
// real reader and diff.classifier v1, as for the other APIs; NotifyConsumerTeamsUseCase then tells the subscribed teams. Karim reads the
// « Changements » page in the words of the page, the catalogue and the notices; payments-team reviews its guide. Microcks, the bindings,
// the forge and the store are the in-memory doubles of ProposedVersionSources.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.Guides;
using Foundry.UnitTest.MigrationGuides;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

namespace Foundry.UnitTest.GrpcChanges;

[Binding]
[Scope(Tag = "grpc-changes")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class GrpcChangesSteps : IDisposable
{
    private const string V1 = "acme.payments.v1.RefundService";
    private const string V2 = "acme.payments.v2.RefundService";
    private const string Owner = "payments-team";
    private const string RefundPath = "protos/acme/payments/v1/refund.proto";

    private static readonly RepositoryName Repository = new(Forge.GitHub, "acme/payments-contracts");
    private static readonly StalenessThreshold Threshold = new(TimeSpan.FromDays(7));

    // What a step says a pull request changes: the text of refund.proto it replaces, and by what.
    private static readonly Dictionary<string, (string Was, string Becomes)> Edits = new()
    {
        ["le numéro de amount passe de 2 à 6"] = ("Money amount = 2;", "Money amount = 6;"),
        ["reason est renommé cause"] = ("string reason", "string cause"),
        ["currency est ajouté"] = ("int32 size = 9;", "int32 size = 9;\n  string currency = 10;"),
        ["note est retiré, son numéro réservé"] = ("  string note = 5;\n", "  reserved 5;\n"),
        ["note est retiré sans réserver son numéro"] = ("  string note = 5;\n", ""),
        ["CreateRefund envoie un flux"] = ("returns (RefundReply);", "returns (stream RefundReply);"),
        ["size passe de int32 à int64"] = ("int32 size", "int64 size"),
        ["size passe de int32 à string"] = ("int32 size", "string size"),
        ["PENDING est renommé WAITING"] = ("PENDING", "WAITING"),
        ["LOST est ajouté à Status"] = ("DONE = 2;", "DONE = 2;\n  LOST = 3;"),
        ["note entre dans destination"] = ("  string note = 5;\n  oneof destination {\n", "  oneof destination {\n    string note = 5;\n"),
        ["WatchRefunds devient FollowRefunds"] = ("WatchRefunds", "FollowRefunds"),
        ["RefundService devient PaybackService"] = ("RefundService", "PaybackService"),
        ["card est d'un type que les fichiers ne déclarent pas"] = ("    Card card = 7;", "    acme.vault.v1.Card card = 7;"),
        ["le champ obligatoire motive est ajouté à RefundReply"] = ("Status status = 2;", "Status status = 2;\n  required string motive = 4;"),
        ["refund_id devient obligatoire"] = ("  string refund_id", "  required string refund_id"),
        ["refund.proto est mal écrit"] = ("message RefundReply {", "message RefundReply"),
        ["refund.proto est écrit en édition 2024"] = ("syntax = \"proto3\"", "edition = \"2024\""),
    };

    private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-grpc-changes-teams-");
    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-grpc-changes-decisions-");
    private readonly ProposedVersionSources sources = new();
    private readonly HeldServices services = new();
    private readonly PassTime clock = new();
    private readonly KeptReviews reviews = new();
    private readonly NoKeptOperations operations = new();
    private string refund = ProposedGrpcPass.Reference("refund");
    private readonly string money = ProposedGrpcPass.Reference("money");
    private PrivateApis privates = PrivateApis.None;
    private string proposed = string.Empty;
    private ApiChangesViewModel? opened;

    public void Dispose()
    {
        teamSpaces.Delete(recursive: true);
        decisions.Delete(recursive: true);
    }

    [Given(@"^acme\.payments\.v1\.RefundService, service gRPC de payments-team, importé dans Microcks$")]
    public void TheServiceInForce()
    {
        sources.Bind(new TeamBinding(new TeamSpaceId(Owner), new RepositoryScope(Forge.GitHub, Repository.Value)));
        Import(V1, "v1", refund, Repository);
    }

    [Given(@"^ConfirmRefund envoie et renvoie le même message RefundReply, en proto2$")]
    public void AMessageBothSentAndReceived()
    {
        refund = refund.Replace("proto3", "proto2", StringComparison.Ordinal).Replace("  rpc WatchRefunds", "  rpc ConfirmRefund (RefundReply) returns (RefundReply);\n  rpc WatchRefunds", StringComparison.Ordinal);
        services.Hold(V1, refund, money);
    }

    [Given(@"^checkout-team abonnée à toute l'API$")]
    public Task SubscribedToTheWholeApi() => SubscribeAsync("checkout-team", null);

    [Given(@"^(\S+) abonnée à (CreateRefund|WatchRefunds)$")]
    public Task SubscribedToAMethod(string team, string method) => SubscribeAsync(team, method);

    [Given(@"^une PR où (?!refund\.proto est (?:trop|réécrit))(.+)$")]
    public Task APullRequestChanges(string change) => ProposeAsync(RefundPath, Changed(Edits[change]));

    [When(@"^une PR change le numéro de amount$")]
    public Task APullRequestRenumbers() => APullRequestChanges("le numéro de amount passe de 2 à 6");

    [Given(@"^une PR où refund\.proto est trop grand$")]
    public Task APullRequestTooLarge() => ProposeAsync(RefundPath, refund + "\n//" + new string('x', 3 * 1024 * 1024));

    [Given(@"^une PR où refund\.proto est réécrit sans rien changer$")]
    public Task APullRequestRewritesTheFile() => ProposeAsync(RefundPath, ProposedGrpcPass.Reference("refund-rewritten"));

    [Given(@"^une PR qui ne change que money\.proto, où units passe de int64 à string$")]
    public Task APullRequestChangesAnImportedFile() => ProposeAsync("protos/acme/common/v1/money.proto", money.Replace("int64 units", "string units", StringComparison.Ordinal));

    [Given(@"^une PR qui ajoute (acme\.\S+)\.(v\d+)\.(\S+), où reason est retiré$")]
    public Task APullRequestAddsAService(string package, string version, string service) =>
        ProposeAsync($"protos/{package.Replace('.', '/')}/{version}/refund.proto", Changed(("  string reason = 3; // Pourquoi\n", "  reserved 3;\n"))
            .Replace("acme.payments.v1", package + "." + version, StringComparison.Ordinal).Replace("RefundService", service, StringComparison.Ordinal));

    [Given(@"^une PR qui ajoute acme\.payments\.v2\.RefundService, où le numéro de amount change$")]
    public Task APullRequestAddsAServiceThatBreaks() =>
        ProposeAsync("protos/acme/payments/v2/refund.proto", Changed(("Money amount = 2;", "Money amount = 6;")).Replace("acme.payments.v1", "acme.payments.v2", StringComparison.Ordinal));

    [Given(@"^une PR qui ajoute acme\.payments\.v2\.RefundService, où CreateRefund envoie un flux$")]
    public Task APullRequestAddsAServiceThatStreams() => ProposeAsync(
        "protos/acme/payments/v2/refund.proto", Changed(Edits["CreateRefund envoie un flux"]).Replace("acme.payments.v1", "acme.payments.v2", StringComparison.Ordinal));

    [Given(@"^la même PR ajoute acme\.payments\.v2\.RefundService$")]
    public Task TheSamePullRequestAddsAService()
    {
        sources.Push(7, "e4f5a6b", proposed);
        sources.AlsoChange(7, "protos/acme/payments/v2/refund.proto", refund.Replace("acme.payments.v1", "acme.payments.v2", StringComparison.Ordinal));
        return PassAsync();
    }

    [When(@"^checkout-team et treasury-team s'abonnent à toute l'API et le catalogue est vérifié à nouveau$")]
    public async Task BothSubscribeAndTheCatalogueIsReadAgain()
    {
        await SubscribeAsync("checkout-team", null);
        await SubscribeAsync("treasury-team", null);
        await PassAsync();
    }

    [When(@"^l'agent demande les changements de la v2 depuis v1$")]
    public async Task TheAgentAsksWhatChanged() => opened = await PageAsync(V2, "v1");

    [Given(@"^la v2 est importée, privée à treasury-team$")]
    public Task TheNextVersionIsImportedPrivate()
    {
        sources.Bind(new TeamBinding(new TeamSpaceId("treasury-team"), new RepositoryScope(Forge.GitHub, "acme/treasury-contracts")));
        Import(V2, "v2", proposed, new RepositoryName(Forge.GitHub, "acme/treasury-contracts"));
        privates = PrivateApis.Of([KeyValuePair.Create(new ApiName(V2), VisibilityDecisions.Of([new VisibilityDecision(
            new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Zoé", new TeamSpaceId("treasury-team")), clock.Now))]))]);
        return PassAsync();
    }

    [Given(@"^la PR est fusionnée et Microcks importe la v2 à côté de la v1$")]
    [When(@"^la PR est fusionnée et Microcks importe la v2 à côté de la v1$")]
    public Task ThePullRequestIsMerged()
    {
        sources.End(7, new PullRequestOutcome(PullRequestState.Merged, clock.Now.AddHours(1)));
        Import(V2, "v2", proposed, Repository);
        clock.Now = clock.Now.AddHours(2);
        return PassAsync();
    }

    [When(@"^Karim ouvre la page « Changements » de RefundService$")]
    public async Task KarimOpensTheChangesPage() => opened = await PageAsync(V1);

    [When(@"^payments-team publie le guide « (.+) » pour ce changement$")]
    public async Task TheOwnerPublishesTheGuide(string explanation)
    {
        var owner = SignedInUser.MemberOf(Owner);
        var review = await new ReviewMigrationGuidesUseCase(sources, operations, reviews, owner).HandleAsync(new ReviewMigrationGuidesQuery(new ApiName(V1)), Token);
        var guide = Assert.Single(review.Guides);
        Assert.Null(guide.Calls);
        Assert.Equal(new ChangeEffectsViewModel("broken", "changed"), guide.Change.Effects);
        await new AcceptMigrationGuideUseCase(sources, operations, reviews, clock, owner)
            .HandleAsync(new AcceptMigrationGuideCommand(new ApiName(V1), new MigrationGuideId(guide.Id), new GuideExplanation(explanation)), Token);
    }

    [Then(@"^la page compare la version (\S+) à la version (\S+)$")]
    public void ThePageComparesTheVersions(string current, string proposing) =>
        Assert.Equal((current, proposing), (Comparison().CurrentVersion, Comparison().ProposedVersion));

    [Then(@"^la page dit que la version v2 s'appelle (\S+)$")]
    public void ThePageNamesTheNextService(string service) => Assert.Equal(service, Comparison().ProposedApi);

    [Then(@"^la page dit que la même PR touche aussi (\S+), sans montrer cette comparaison$")]
    public void ThePageNamesTheOtherService(string service) => Assert.Equal(service, Comparison().LeftAside);

    [Then(@"^la page montre ces changements :$")]
    public void ThePageShowsTheseChanges(DataTable expected)
    {
        Assert.True(opened!.Grpc);
        Assert.Equal(
            expected.Rows.Select(row => (row["élément"], row["utilisé par"], row["changement"], row["classement"])).Order(),
            Comparison().Operations.SelectMany(operation => operation.Changes.Select(change => (
                Said(GrpcChangeWords.Kind(operation.Grpc!)) + " " + operation.Grpc!.Name, string.Join(", ", operation.Grpc.Calls), Described(change), Verdict(change)))).Order());
    }

    [Then(@"^la page classe « (.+) » comme (\S+)$")]
    public void ThePageClassifies(string change, string verdict) => Assert.Equal(verdict, Verdict(TheChange(change)));

    [Then(@"^sous « (.+) », la page dit « (.+) »$")]
    public void ThePageTellsTheEffects(string change, string effects) => Assert.Equal(effects, Said(GrpcChangeWords.Effects(TheChange(change).Effects!)));

    [Then(@"^aucun message n'est annoncé renommé$")]
    public void NoMessageIsRenamed() => Assert.DoesNotContain(Changes(), change => change.Kind == "renamed");

    [Then(@"^le catalogue garde deux services, chacun avec son équipe$")]
    public async Task TheCatalogueKeepsBoth()
    {
        var kept = (await sources.ReadAsync(Token))!.Entries;
        Assert.Equal([V1, V2], kept.Select(entry => entry.Name().Value));
        Assert.All(kept, entry => Assert.Equal([new TeamSpaceId(Owner)], entry.Owner().Teams));
    }

    [Then(@"^la page de la v2 compare la version v1 à la version v2$")]
    public async Task ThePageOfTheNextVersion()
    {
        opened = await PageAsync(V2);
        Assert.False(opened.FirstVersion);
        ThePageComparesTheVersions("v1", "v2");
    }

    [Then(@"^la page de la v1 compare la version v1 à la version v2, fusionnée$")]
    public async Task ThePageOfTheFormerVersion()
    {
        opened = await PageAsync(V1);
        ThePageComparesTheVersions("v1", "v2");
        Assert.Equal(VersionComparisonViewModel.Merged, Comparison().State);
    }

    [Then(@"^au catalogue, la carte de RefundService porte « changement cassant »$")]
    public async Task TheCardTellsTheBreak() =>
        Assert.True(Assert.Single((await new ReadCatalogueUseCase(sources, operations, Threshold, clock, SignedInUser.MemberOf())
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), Token)).Apis).Breaking);

    [Then(@"^sous « (.+) », la page montre le guide « (.+) », relu par (\S+)$")]
    public void ThePageShowsTheGuide(string change, string explanation, string team)
    {
        var guide = TheChange(change).Guide!;
        Assert.Equal((true, explanation, team), (guide.Published, guide.Explanation, guide.ReviewedBy));
    }

    [Then(@"^l'espace de (\S+) montre l'avis de RefundService v1 → (v\d) sur (.+)$")]
    public async Task TheTeamSpaceShowsTheNotice(string team, string proposing, string element)
    {
        var notice = Assert.Single((await NoticesAsync(team)).Notices);
        Assert.Equal((V1, "v1", proposing), (notice.Api, notice.CurrentVersion, notice.ProposedVersion));
        var noticed = Assert.Single(notice.Operations);
        Assert.Equal((element, team), (noticed.Operation, noticed.SubscribedTeam));
    }

    [Then(@"^(\S+) ne reçoit aucun avis$")]
    public async Task TheTeamReceivesNoNotice(string team) => Assert.Empty((await NoticesAsync(team)).Notices);

    [Then(@"^la page n'annonce aucun changement$")]
    public void ThePageAnnouncesNoChange() => Assert.Empty(opened!.Comparisons);

    [Then(@"^la page dit que Foundry n'a pas comparé le message (\S+)$")]
    public void ThePageSaysWhatWasNotCompared(string type)
    {
        var place = Assert.Single(Comparison().NotCompared.Places);
        Assert.Equal(("undeclared", type), (place.Kind, Assert.Single(place.Location)));
    }

    [Then(@"^la page dit que Foundry n'a pas pu classer les changements$")]
    public void ThePageSaysItCouldNotCompare() => Assert.True(Comparison().Unavailable);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string Changed((string Was, string Becomes) edit)
    {
        Assert.Contains(edit.Was, refund, StringComparison.Ordinal);
        return refund.Replace(edit.Was, edit.Becomes, StringComparison.Ordinal);
    }

    private void Import(string service, string version, string proto, RepositoryName repository)
    {
        sources.ImportWithoutContract(new ImportedApi(ApiIdentity.Of(service, version), [repository], []) { Protocol = ImportedApiProtocol.Grpc, ImportedAt = clock.Now.AddDays(-8) });
        services.Hold(service, proto, money);
    }

    private Task ProposeAsync(string path, string proto)
    {
        proposed = proto;
        sources.Open(Repository, 7, "a1b2c3d", path, proto);
        return PassAsync();
    }

    private async Task PassAsync()
    {
        await ProposedGrpcPass.Over(sources, services, clock).HandleAsync(new ProjectCatalogueCommand(PassId.New()), Token);
        await new NotifyConsumerTeamsUseCase(new HidingCatalogue(sources, privates), operations, new TeamContextConsumerTeams(
                new TeamSpaceServices(new FileSystemTeamServices(teamSpaces.FullName)), new TeamSpaceSubscriptions(Subscriptions())), Notices())
            .HandleAsync(new NotifyConsumerTeamsCommand(PassId.New()), Token);
    }

    private Task<ApiChangesViewModel> PageAsync(string service, string? since = null) =>
        new ReadApiChangesUseCase(new HidingCatalogue(sources, privates), operations, reviews, new CatalogueFreshness(Threshold, clock), SignedInUser.MemberOf("checkout-team"))
            .HandleAsync(new ReadApiChangesQuery(new ApiName(service)) { Since = since }, Token);

    private Task SubscribeAsync(string team, string? operation) =>
        new DeclareSubscriptionUseCase(Subscriptions(), clock, SignedInUser.MemberOf(team))
            .HandleAsync(new DeclareSubscriptionCommand(new TeamSpaceId(team), SubscriptionSubject.Named(V1, operation)!), Token);

    private Task<ConsumerNoticesViewModel> NoticesAsync(string team) =>
        new ReadConsumerNoticesUseCase(Notices(), Contributor.OfTheTeam).HandleAsync(new ReadConsumerNoticesQuery(new TeamSpaceId(team)), Token);

    private FileSystemTeamSubscriptions Subscriptions() => new(teamSpaces.FullName);

    private FileConsumerNotices Notices() => new(decisions.FullName);

    private VersionComparisonViewModel Comparison() => Assert.Single(opened!.Comparisons);

    private IEnumerable<ApiChangeViewModel> Changes() => Comparison().Operations.SelectMany(operation => operation.Changes);

    private ApiChangeViewModel TheChange(string words)
    {
        var shown = Changes().Where(change => Described(change) == words).ToList();
        Assert.True(shown.Count == 1, $"« {words} » is not among: {string.Join(" / ", Changes().Select(Described))}");
        return shown[0];
    }

    private static string Verdict(ApiChangeViewModel change) => change.Verdict switch
    {
        "breaking" => "cassant",
        "risky" => "risqué",
        _ => change.Verdict,
    };

    private static string Described(ApiChangeViewModel change) => Said(ChangesContextWords.Change(change));

    private static string Said(Phrase phrase) => new MessagesOperationContextWording().Said(phrase, Language.French);
}
