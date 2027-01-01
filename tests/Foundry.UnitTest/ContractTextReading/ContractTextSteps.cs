using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;
using Reqnroll;

// Bindings of contract-text.feature (FR-204, FR-205) at the use-case level: the agent reads with the rights of its person (ReadContractTextUseCase).
// The catalogue is the one the last pass kept, in memory; Microcks holds the texts of the table.
namespace Foundry.UnitTest.ContractTextReading;

[Binding]
[Scope(Tag = "contract-text")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ContractTextSteps : IKeptCatalogueGateway, IApiContractTextsGateway, IEventContractTextsGateway
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 28, 6, 0, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");

    private readonly List<CatalogueEntry> entries = [];
    private readonly Dictionary<ApiIdentity, string> texts = [];
    private readonly HashSet<ApiIdentity> onlyProposed = [];
    private readonly Dictionary<ApiName, VisibilityDecisions> visibilities = [];
    private bool passed = true;
    private ContractTextViewModel? read;
    private WrittenContract? written;
    private Exception? refusal;

    private ContractTextViewModel Read => read ?? throw new InvalidOperationException("nothing was read", refusal);

    [Given(@"^le catalogue de la dernière passe, vu par Karim, de checkout :$")]
    public void TheCatalogue(Table table)
    {
        foreach (var row in table.Rows)
        {
            var api = ApiIdentity.Of(row["API"], row["version"]);
            var owner = row["équipe"].Length == 0 ? ApiOwner.Common() : ApiOwner.Of([new TeamSpaceId(row["équipe"])]);
            entries.Add(new CatalogueEntry(new ServedApi(api, new ApiProtocol(row["protocole"])), new ApiImport(owner, new ImportDate(Pass))));
            texts[api] = Written(row["contrat importé"]);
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

    [Given(@"^Microcks n'a plus de contrat pour acme-payments$")]
    public void MicrocksLostTheContract() => texts.Remove(Payments);

    [Given(@"^le contrat d'acme-payments n'est pas du YAML$")]
    public void NotYaml() => texts[Payments] = "openapi: [3.0.3 # oubli\ntitle: 'x";

    [Given(@"^aucune passe n'a encore eu lieu$")]
    public void BeforeTheFirstPass() => passed = false;

    [Given(@"^le contrat d'acme-payments est vide$")]
    public void Empty() => texts[Payments] = "";

    [Given(@"^le contrat d'acme-payments a 2 lignes, de (\d+) et (\d+) caractères$")]
    public void OfTwoLines(int first, int second) => texts[Payments] = $"- {new string('x', first - 2)}\n- {new string('x', second - 2)}\n";

    [Given(@"^le contrat d'acme-payments a (\d+) lignes$")]
    public void OfThatManyLines(int lines) => Write(lines, []);

    [Given(@"^le contrat d'acme-payments a (\d+) lignes, dont les lignes ([\d, ]+) contiennent « refundReason »$")]
    public void OfLinesWithTheWord(int lines, string containing) => Write(lines, [.. containing.Split(", ").Select(Number)]);

    [Given(@"^le contrat d'acme-payments a (\d+) lignes, dont les lignes (\d+) à (\d+) contiennent « refundReason »$")]
    public void OfAnIntervalWithTheWord(int lines, int first, int last) => Write(lines, [.. Enumerable.Range(first, last - first + 1)]);

    [Given(@"^le contrat d'acme-payments a (\d+) lignes de (\d+) caractères$")]
    public void OfLongLines(int lines, int length) => texts[Payments] = string.Join('\n', Enumerable.Repeat("- " + new string('x', length - 2), lines)) + "\n";

    [Given(@"^acme-payments 3.0.0, servie par Microcks et seulement proposée par une pull request$")]
    public void ServedForAPullRequest()
    {
        var proposed = ApiIdentity.Of("acme-payments", "3.0.0");
        entries.Insert(0, new CatalogueEntry(new ServedApi(proposed, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(Pass))));
        texts[proposed] = "openapi: 3.0.3";
        onlyProposed.Add(proposed);
    }

    [When(@"^l'agent de Karim lit le texte du contrat d'(\S+)$")]
    public Task HeReads(string api) => ReadAsync(api, new ExcerptAsked(null, null), SignedInUser.MemberOf("checkout"));

    [When(@"^l'agent de Karim lit le texte du contrat d'acme-payments à partir de la ligne (\d+)$")]
    public Task HeReadsFrom(int line) => ReadAsync("acme-payments", new ExcerptAsked(line, null), SignedInUser.MemberOf("checkout"));

    [When(@"^l'agent de Karim cherche « (.+) » dans le contrat d'acme-payments$")]
    public Task HeLooksFor(string word) => ReadAsync("acme-payments", new ExcerptAsked(null, word), SignedInUser.MemberOf("checkout"));

    [When(@"^l'agent de Karim cherche « (.+) » dans le contrat d'acme-payments, à partir de la ligne (\d+)$")]
    public Task HeLooksForFrom(string word, int line) => ReadAsync("acme-payments", new ExcerptAsked(line, word), SignedInUser.MemberOf("checkout"));

    [When(@"^l'agent de Claire, de paiements, lit le texte du contrat d'(\S+)$")]
    public Task ClaireReads(string api) => ReadAsync(api, new ExcerptAsked(null, null), SignedInUser.MemberOf("paiements"));

    [When(@"^l'agent de Léa, de Lumen Bank, lit le texte du contrat d'acme-payments$")]
    public Task LeaReads() => ReadAsync("acme-payments", new ExcerptAsked(null, null), PartnerUser.Of("lumen-bank"));

    [Then(@"^il reçoit (\S+) (\d\S+), lignes 1 à (\d+) sur (\d+) :$")]
    public void HeReceives(string api, string version, int last, int total, string text)
    {
        Assert.Equal(new ContractTextViewModel(ApiIdentity.Of(api, version), new ContractExcerpt(new(new(new(1, last), total), Written(text)), new([]))), Read);
    }

    [Then(@"^il reçoit les lignes (\d+) à (\d+) sur (\d+)$")]
    public void HeReceivesTheLines(int first, int last, int total)
    {
        Assert.Equal((first, last, total), (Read.Excerpt.Part.Lines.Span.From, Read.Excerpt.Part.Lines.Span.To, Read.Excerpt.Part.Lines.Total));
        var written = Read.Excerpt.Part.Text.Split('\n');
        Assert.Equal(last - first + 1, written.Length);
        Assert.Equal(Numbered(written, first), written);
    }

    [Then(@"^le texte reçu a (\d+) caractères$")]
    public void OfThatLength(int length) => Assert.Equal(length, Read.Excerpt.Part.Text.Length);

    [Then(@"^il apprend que le mot est aux lignes ([\d, ]+)$")]
    public void TheWordIsAt(string lines) => Assert.Equal(lines.Split(", ").Select(Number), Read.Excerpt.Found);

    [Then(@"^il apprend que le mot est aux lignes (\d+) à (\d+)$")]
    public void TheWordIsFrom(int first, int last) => Assert.Equal(Enumerable.Range(first, last - first + 1), Read.Excerpt.Found);

    [Then(@"^il apprend que le mot n'est à aucune ligne$")]
    public void TheWordIsNowhere() => Assert.Empty(Read.Excerpt.Found);

    [When(@"^Foundry relit pour checkout le contrat d'(\S+)$")]
    public async Task FoundryReads(string api) => refusal = await Record.ExceptionAsync(async () =>
        written = await new WrittenContracts(this, this, this).InForceAsync(new ApiName(api), [new TeamSpaceId("checkout")], TestContext.Current.CancellationToken));

    [Then(@"^Foundry a le contrat d'acme-payments 2\.3\.0 tel que l'équipe l'a écrit$")]
    public void FoundryHasItWhole() => Assert.Equal(new WrittenContract(Payments, texts[Payments]), written);

    [Then(@"^c'est le contrat de la version (\S+)$")]
    public void OfTheVersion(string version) => Assert.Equal(version, Read.Api.Version.Value);

    [Then(@"^il lit « (.+) »$")]
    public void HeIsRefused(string reason) => Assert.Equal(reason, refusal?.Message);

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) =>
        Task.FromResult(!passed ? null : InternalCatalogue.Of(CatalogueEntries.MostRecentOf(entries), new CataloguePass(
            new CatalogueTimeline(Pass, VersionsInForce.Of(entries.Where(entry => entry.Proposal is null).Select(entry => entry.Api.Identity).Except(onlyProposed), onlyProposed)),
            ProposedVersions.Of(VersionComparisons.None))));

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of(visibilities));

    ValueTask<ImportedContractText?> IApiContractTextsGateway.TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Events(api) ? throw new InvalidOperationException("an OpenAPI text is asked of an Events API") : Imported(api);

    ValueTask<ImportedContractText?> IEventContractTextsGateway.EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Events(api) ? Imported(api) : throw new InvalidOperationException("an AsyncAPI text is asked of a REST API");

    ValueTask<CatalogueOperationDescription?> IApiContractTextsGateway.OperationsAsync(string content, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("a reading of the text describes nothing");

    ValueTask<CatalogueOperationDescription?> IApiContractTextsGateway.EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("a reading of the text describes nothing");

    private static int Number(string line) => int.Parse(line, CultureInfo.InvariantCulture);

    private static string Written(string inTheTable) => inTheTable.Replace("\\n", "\n", StringComparison.Ordinal).Replace("\\r", "\r", StringComparison.Ordinal);

    /// <summary>The lines as <see cref="Write"/> numbered them from this one on; those of another contract, as they are.</summary>
    private static IEnumerable<string> Numbered(string[] written, int first) =>
        written.Select((line, index) => line.StartsWith("- line", StringComparison.Ordinal) ? $"- line {first + index}{(line.EndsWith("refundReason", StringComparison.Ordinal) ? " refundReason" : "")}" : line);

    private bool Events(ApiIdentity api) => entries.Exists(entry => entry.Api.Identity == api && entry.Api.ServesEvents());

    private ValueTask<ImportedContractText?> Imported(ApiIdentity api) =>
        ValueTask.FromResult(texts.TryGetValue(api, out var text) ? new ImportedContractText("imported-from-a-repository", text) : null);

    private void Write(int lines, int[] containing) =>
        texts[Payments] = string.Concat(Enumerable.Range(1, lines).Select(line => $"- line {line}{(containing.Contains(line) ? " refundReason" : "")}\n"));

    private async Task ReadAsync(string api, ExcerptAsked asked, IUserAuthorization person) => refusal = await Record.ExceptionAsync(async () =>
        read = await new ReadContractTextUseCase(this, this, this, new YamlUncommentedContracts(), person)
            .HandleAsync(new ReadContractTextQuery(new ApiName(api), asked), TestContext.Current.CancellationToken));
}
