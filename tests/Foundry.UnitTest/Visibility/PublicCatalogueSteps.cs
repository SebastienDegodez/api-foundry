using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Reqnroll;

// Bindings of public-catalogue.feature: the « public » view of the catalogue at the use-case level (A5.2, AC-01 to AC-06).
// The internal view and the operations are the documents the last pass kept (KeptCatalogue, KeptOperations); the decisions
// are kept in the real file journal and the public view in the real file store, in a temporary directory. Each decision
// is followed by a projection of the public view, as the entry point does (ChooseApiVisibilityUseCase, then
// ProjectPublicCatalogueUseCase). An agent that is not signed in reads the index (ReadPublicCatalogueUseCase, then
// WritePublicCatalogueIndexUseCase) and the Markdown of an API (ReadPublicApiUseCase, then WritePublicApiContextUseCase),
// with the words of the message files. The real routes are walked by Foundry.IntegrationTest (PublicCatalogueApiTest).
namespace Foundry.UnitTest.Visibility;

[Binding]
[Scope(Tag = "public-catalogue")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PublicCatalogueSteps : IDisposable
{
    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);

    private readonly List<CatalogueEntry> entries = [];
    private readonly KeptOperations operations = new();
    private readonly InstanceClock clock = new();
    private readonly string directory = Path.Combine(Path.GetTempPath(), "foundry-public-" + Guid.NewGuid().ToString("N"));
    private readonly TeamsKnown teams = new("payments-team", "checkout-service") { Repositories = [new RepositoryName(Forge.GitHub, "acme/payments-contracts")] };
    private KeptCatalogue catalogue = new();
    private string written = string.Empty;
    private string? index;
    private readonly List<string> refusals = [];

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Given(@"^(\S+) v(\S+) de (\S+), avec (?:les opérations|l'opération) (.+), au catalogue$")]
    public void AnApiOfTheCatalogue(string name, string version, string team, string named)
    {
        var api = ApiIdentity.Of(name, version);
        entries.Add(new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest),
            new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero)))));
        operations.Describe(api, new CatalogueOperationDescription([.. named.Split(" et ").Select(operation =>
            new CatalogueOperation("GET /" + operation.Replace('.', '/'), operation, null, [new("id", "path", new("string", null, null, null), true, NoRule)]))]));
    }

    [Given(@"^le contrat d'acme-payments écrit « (.+) » dans la description de refunds\.create$")]
    public async Task TheContractWrites(string text)
    {
        var api = entries[0].Api.Identity;
        var described = (await operations.ReadAsync(api, TestContext.Current.CancellationToken))!;
        operations.Describe(api, described with { Operations = [described.Operations[0] with { Description = text }, .. described.Operations.Skip(1)] });
        written = text;
    }

    [Given(@"^les noms des équipes ne se lisent plus$")]
    public void TheNamesAreNotRead() => teams.Unreadable = true;

    [When(@"^les noms des équipes se lisent de nouveau$")]
    public void TheNamesAreReadAgain() => teams.Unreadable = false;

    [Then(@"^la description de refunds\.create est (montrée|retenue) sans connexion$")]
    public async Task TheDescriptionIsRead(string read)
    {
        var document = await Store().ReadAsync(TestContext.Current.CancellationToken);
        Assert.Equal(read == "montrée" ? written : null, document!.Named(entries[0].Name())!.Operations!.Operations[0].Description);
        // The Markdown escapes some signs of a text: its first word is enough to tell it.
        Assert.Equal(read == "montrée", (await MarkdownOf("acme-payments")).Contains(written.Split(' ')[0] + " ", StringComparison.Ordinal));
    }

    [When(@"^une passe du catalogue faite le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    [Given(@"^une passe du catalogue faite le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task APassOfTheCatalogue(string day, string time)
    {
        clock.Now = At(day, time);
        catalogue = new KeptCatalogue(InternalCatalogue.Of(CatalogueEntries.Of(entries, []), new CataloguePass(clock.Now, VersionComparisons.None)));
        await Project();
    }

    [Given(@"^Inès rend (\S+) (publique|interne|privée) le (\d{4}-\d{2}-\d{2})$")]
    public async Task InesChooses(string name, string visibility, string day)
    {
        clock.Now = At(day, "09:00");
        var visibilityOf = visibility switch
        {
            "publique" => ApiVisibility.Public,
            "privée" => ApiVisibility.Private,
            _ => ApiVisibility.Internal,
        };
        await new ChooseApiVisibilityUseCase(catalogue, Journal(), clock, new SignedInUser([new TeamSpaceId("payments-team")], administrator: true) { Manages = true })
            .HandleAsync(new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(name), visibilityOf, "Inès"), TestContext.Current.CancellationToken);
        await Project();
    }

    [When(@"^un agent non connecté lit /llms\.txt$")]
    public async Task AnAgentReadsTheIndex()
    {
        var view = await new ReadPublicCatalogueUseCase(Store()).HandleAsync(new ReadPublicCatalogueQuery(), TestContext.Current.CancellationToken);
        index = new WritePublicCatalogueIndexUseCase(new MessagesOperationContextWording()).Handle(new WritePublicCatalogueIndexQuery(view, Language.French));
    }

    [When(@"^un agent non connecté lit le Markdown d'(\S+), puis celui d'(\S+)$")]
    public async Task AnAgentReadsTwoMarkdowns(string first, string second)
    {
        refusals.Add(await RefusalOf(first));
        refusals.Add(await RefusalOf(second));
    }

    [Then(@"^l'index ne cite ni (\S+) ni (\S+)$")]
    public void TheIndexCitesNeither(string first, string second)
    {
        Assert.DoesNotContain(first, Index(), StringComparison.Ordinal);
        Assert.DoesNotContain(second, Index(), StringComparison.Ordinal);
    }

    [Then(@"^l'index ne cite pas (\S+)$")]
    public void TheIndexDoesNotCite(string name) => Assert.DoesNotContain(name, Index(), StringComparison.Ordinal);

    [Then(@"^l'index cite (\S+), version (\S+), avec l'adresse de son Markdown$")]
    public void TheIndexCites(string name, string version) =>
        Assert.Contains($"- [{name}](/api/portal/apis/{name}/context.md): version {version} · REST", Index(), StringComparison.Ordinal);

    [Then(@"^le Markdown d'(\S+) lu sans connexion cite (\S+) et (\S+)$")]
    public async Task TheMarkdownCites(string name, string first, string second)
    {
        var markdown = await MarkdownOf(name);
        Assert.Contains(first, markdown, StringComparison.Ordinal);
        Assert.Contains(second, markdown, StringComparison.Ordinal);
    }

    [Then(@"^le Markdown d'(\S+) lu sans connexion ne cite pas (\S+)$")]
    public async Task TheMarkdownDoesNotCite(string name, string text) => Assert.DoesNotContain(text, await MarkdownOf(name), StringComparison.Ordinal);

    [Then(@"^les deux lectures sont refusées avec la même réponse$")]
    public void BothReadingsAreRefusedAlike()
    {
        Assert.Equal(2, refusals.Count);
        Assert.All(refusals, refusal => Assert.Equal(ApiNotInCatalogueException.Reason, refusal));
    }

    [Then(@"^le Markdown d'(\S+) lu sans connexion est refusé comme celui d'une API inexistante$")]
    public async Task TheMarkdownIsRefusedAsNonexistent(string name) => Assert.Equal(ApiNotInCatalogueException.Reason, await RefusalOf(name));

    private Task Project() =>
        new ProjectPublicCatalogueUseCase(catalogue, PublicContentOf.Of(operations, teams, new PartnerCompany(new PartnerCompanyId("norda-bank"), "Norda Bank")), Journal(), new FilePartnerDecisionJournal(directory), Store()).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);

    private async Task<string> MarkdownOf(string name)
    {
        var read = await new ReadPublicApiUseCase(Store()).HandleAsync(new ReadPublicApiQuery(new ApiName(name)), TestContext.Current.CancellationToken);
        return new WritePublicApiContextUseCase(new MessagesOperationContextWording()).Handle(new WritePublicApiContextQuery(read, Language.French));
    }

    private async Task<string> RefusalOf(string name)
    {
        var refused = await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => MarkdownOf(name));
        return refused.Message;
    }

    private FileVisibilityJournal Journal() => new(directory);

    private FilePublicCatalogueStore Store() => new(directory);

    private string Index() => index ?? throw new InvalidOperationException("no index was read");

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private sealed class KeptOperations : IKeptApiOperationsGateway
    {
        private readonly Dictionary<ApiIdentity, CatalogueOperationDescription> kept = [];

        public void Describe(ApiIdentity api, CatalogueOperationDescription described) => kept[api] = described;

        public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult(kept.GetValueOrDefault(api));

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<OperationsTraffic?>(null);

        public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

        public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);
    }
}
