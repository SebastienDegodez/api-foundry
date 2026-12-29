// Bindings of agent-operation.feature: what the tool get_operation of API Foundry MCP answers the agent of Karim, at the
// use-case level (FR-203, FR-205, NFR-02, NFR-05). The tool calls GET /api/portal/apis/{name}/context.md?operation= with
// Karim's own token, so the agent reads what the entry point composes: the page of the operation (ReadApiOperationUseCase),
// written in Markdown (WriteOperationContextUseCase), with the words of the message files. The catalogue, its operations,
// their traffic and the requests of its examples are kept in memory, as a pass keeps them; the gateway and its tokens are
// the integration test of API Foundry MCP (Foundry.IntegrationTest/Mcp). Hours in UTC. A number of French groups its
// digits with a narrow no-break space: the steps write a plain space.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "agent-operation")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class AgentOperationSteps
{
    private const string RefundsKey = "POST /refunds";
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);
    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);
    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout-team");

    private readonly CatalogueSources stores = new();
    private readonly List<CatalogueEntry> entries = [];
    private readonly List<ImportedExampleRequest> requests = [];
    private readonly List<string> privates = [];
    private readonly List<Exception> refusals = [];
    private ApiIdentity payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private CatalogueOperation refunds = new(RefundsKey, "refunds.create", "remboursements",
    [
        new("paymentId", "body", new("string", null, null, null), true, NoRule),
        new("amount", "body", new("integer", null, null, "centimes"), true,
            NoRule with { Minimum = new CatalogueBound("1", false), Maximum = new CatalogueBound("99999999", false) }),
    ]);

    private Uri mocks = new("https://microcks.acme.internal");
    private DateTimeOffset countedAt = Pass;
    private int calls;
    private ApiOperationViewModel? page;
    private string answer = string.Empty;

    [Given(@"^le catalogue tient (\S+) (\S+), de (\S+), dont le mock est à l'adresse « (\S+) »$")]
    public void TheCatalogueHolds(string name, string version, string team, string mock)
    {
        payments = ApiIdentity.Of(name, version);
        mocks = new Uri(new Uri(mock).GetLeftPart(UriPartial.Authority));
        entries.Add(Entry(payments, team));
    }

    [Given(@"^le trafic d'\S+ compté le (\S+) à (\S+), avec (\d+) appels de refunds\.create$")]
    public void TheTrafficCounted(string day, string time, int count) =>
        (countedAt, calls) = (DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal), count);

    [Given(@"^l'exemple relu « (\S+) » de refunds\.create, de provenance « (.+) », de requête (\{.*\}) et de réponse (\d{3}) (\{.*\})$")]
    public void AReviewedExample(string example, string origins, string request, string status, string response)
    {
        var delivered = new DeliveredApiExample(
            new ExampleOfOperation(new OperationKey(RefundsKey), example),
            new ExampleTrace(
                new ExampleMaking(new ExampleAnswer("nominal", status), origins.Split(", ").ToValueList()),
                new ExampleEndorsement(new ExampleReviewer("Inès Garnier", Pass.AddDays(-1)), Pass.AddDays(-1))));
        entries[0] = entries[0].ExaminedAs(ApiExamples.Of([.. entries[0].Examples.All, delivered]));
        requests.Add(new ImportedExampleRequest(RefundsKey, example, "POST", "/refunds", string.Empty, new Dictionary<string, string>(), request)
        {
            Response = new ImportedExampleResponse(status, response),
        });
    }

    [Given(@"^(\d+) exemples relus de refunds\.create, dont la réponse compte (\d+) caractères$")]
    public void LongReviewedExamples(int count, int length)
    {
        for (var at = 1; at <= count; at++)
        {
            AReviewedExample("exemple-" + at, "technique", "{}", "201", new string((char)('0' + at), length));
        }
    }

    [Given(@"^(\S+), privée à (\S+), dont l'opération (\S+)$")]
    public async Task APrivateApi(string name, string team, string operation)
    {
        var api = ApiIdentity.Of(name, "1.0.0");
        entries.Add(Entry(api, team));
        privates.Add(name);
        await Keep(api, [new CatalogueOperation("GET /entries", operation, null, [])]);
    }

    [Given(@"^(\S+), seulement proposée par (\S+)$")]
    public void AProposedApi(string name, string team) => entries.Add(CatalogueEntry.WithoutContract(
        new ServedApi(ApiIdentity.Of(name, "0.1.0"), ApiProtocol.Rest), ApiOwner.Of([new TeamSpaceId(team)]),
        new ContractProposal(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(Pass, null)), new ProposedShape([]))));

    [Given(@"^le contrat décrit refunds\.create par « (.+) »$")]
    public void TheContractDescribes(string description) =>
        refunds = refunds with { Description = description.Replace(@"\n", "\n", StringComparison.Ordinal) };

    [When(@"^l'agent de Karim lit (\S+) d'(\S+)$")]
    public async Task TheAgentReads(string operation, string name) => await Read(name, operation);

    [When(@"^l'agent de Karim lit (\S+) d'(\S+), puis d'(\S+), puis d'(\S+)$")]
    public async Task TheAgentReadsEach(string operation, string first, string second, string third)
    {
        foreach (var name in (string[])[first, second, third])
        {
            await Read(name, operation);
        }
    }

    [Then("^il reçoit les champs de la page, leurs types et leurs règles$")]
    public void TheFieldsOfThePage()
    {
        Assert.Equal(["paymentId", "amount"], Page().Fields.Select(field => field.Name));
        Assert.Contains(Blocks(), block => block.Take(3).SequenceEqual(["Champ : paymentId", "Type : chaîne", "Règle : requis"]));
        Assert.Contains(Blocks(), block => block.Take(3).SequenceEqual(["Champ : amount", "Type : entier en centimes", "Règle : requis · de 1 à 99 999 999"]));
    }

    [Then(@"^il reçoit l'adresse du mock « (\S+) »$")]
    public void TheMock(string address) => Assert.Contains(Blocks(), block => block.SequenceEqual([address]));

    [Then(@"^il reçoit l'exemple « (\S+) » avec sa provenance, la requête (\{.*\}) et la réponse (\d{3}) (\{.*\})$")]
    public void TheExampleAndItsExchange(string example, string request, string status, string response)
    {
        var blocks = Blocks();
        var facts = Assert.Single(blocks, block => block[0] == example);
        Assert.Contains("provenance : technique", facts);
        var at = blocks.IndexOf(facts);
        Assert.Equal([request], blocks[at + 1]);
        Assert.Equal([response], blocks[at + 2]);
        Assert.Contains(French.Text("ui.operations.examples.request"), Outside());
        Assert.Contains(French.Text("ui.operations.examples.response", status), Outside());
        Assert.DoesNotContain(French.Text("operation.context.example.withheld"), Outside());
    }

    [Then("^il reçoit « (.+) » et « (.+) », comme la page$")]
    public void TheCountAndTheDate(string count, string date)
    {
        var traffic = Page().Traffic ?? throw new InvalidOperationException("the page counts no traffic");
        Assert.Equal((calls, countedAt), (traffic.Calls, traffic.CountedAt));
        Assert.Single(Outside(), line => line.StartsWith(count + " · " + date + " · ", StringComparison.Ordinal));
    }

    [Then(@"^il reçoit l'exemple « (\S+) » sans sa requête ni sa réponse, et la raison$")]
    public void TheExampleAlone(string example)
    {
        Assert.Single(Blocks(), block => block[0] == example);
        Assert.Contains(French.Text("operation.context.example.withheld"), Outside());
        Assert.DoesNotContain(French.Text("ui.operations.examples.request"), Outside());
    }

    [Then(@"^il reçoit les (\d+) exemples par leur nom, et la réponse des (\d+) premiers seulement$")]
    public void TheFirstExamplesInFull(int count, int full)
    {
        var examples = Page().Examples.Reviewed;
        Assert.Equal(count, examples.Count);
        Assert.All(examples, example => Assert.Single(Blocks(), block => block[0] == example.Example));
        Assert.Equal(examples.Take(full), examples.Where(example => Blocks().Any(block => block.SequenceEqual([example.Exchange!.Response!]))));
    }

    [Then(@"^il apprend que la requête et la réponse de (\d+) exemple manquent, et que Karim les lit sur la page$")]
    public void HowManyAreCut(int cut) => Assert.Single(Outside(), French.Text("operation.context.example.cut.one", cut.ToString(CultureInfo.InvariantCulture)));

    [Then(@"^la réponse entière compte au plus (\d+) caractères$")]
    public void TheWholeAnswerIsBounded(int most) => Assert.InRange(answer.Length, 1, most);

    [Then("^la réponse ne contient ni « (.+) » ni « (.+) »$")]
    public void NeitherIsAnswered(string first, string second) =>
        Assert.All([first, second], value => Assert.DoesNotContain(value, answer, StringComparison.Ordinal));

    [Then("^les trois réponses sont le même refus « (.+) », au nom demandé près$")]
    public void TheSameRefusal(string reason)
    {
        Assert.Equal(["acme-ledger", "acme-loyalty", "acme-fantome"], refusals.Select(refusal => Assert.IsType<ApiNotInCatalogueException>(refusal).Api.Value));
        Assert.All(refusals, refusal => Assert.Equal(reason, refusal.Message));
    }

    [Then("^il reçoit « (.+) » et les noms « (.+) » et « (.+) »$")]
    public void TheNamesOfTheOperations(string said, string first, string second)
    {
        var refused = Assert.IsType<OperationNotFoundException>(Assert.Single(refusals));
        Assert.StartsWith(said, French.Text(OperationNotFoundException.Reason), StringComparison.Ordinal);
        Assert.Equal([first, second], refused.Known);
    }

    [Then("^la description est dans un bloc « (.+) », et aucune ligne hors des blocs n'en vient$")]
    public void TheDescriptionStaysInItsBlock(string announced)
    {
        var lines = refunds.Description!.Split('\n');
        Assert.Contains(Blocks(), block => block.SequenceEqual(lines));
        Assert.Contains(announced + " :", Outside());
        Assert.DoesNotContain(Outside(), lines.Contains);
    }

    private static CatalogueEntry Entry(ApiIdentity api, string team) =>
        new(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(Pass)));

    private async Task Keep(ApiIdentity api, IReadOnlyList<CatalogueOperation> operations)
    {
        var described = new CatalogueOperationDescription(operations);
        var observed = new ObservedApiTraffic(api, [new ObservedOperationTraffic(RefundsKey, calls, [new ObservedFieldTraffic("amount", calls)])]);
        await stores.WriteAsync(api, described, OperationsTraffic.Of(countedAt, described, observed), requests, TestContext.Current.CancellationToken);
    }

    /// <summary>What the entry point does for the tool: the page of the operation as Karim sees it, then its Markdown in French.</summary>
    private async Task Read(string name, string operation)
    {
        await Keep(payments, [new CatalogueOperation("POST /payments/{paymentId}/capture", "payments.capture", "paiements", []), refunds]);
        var kept = new Kept(InternalCatalogue.Of(CatalogueEntries.Of(entries, []), new CataloguePass(Pass, VersionComparisons.None)), privates);
        var read = new ReadApiOperationUseCase(kept, stores, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), new InstanceClock { Now = Pass }), mocks, Karim);
        try
        {
            page = await read.HandleAsync(new ReadApiOperationQuery(new ApiName(name), operation), TestContext.Current.CancellationToken);
            answer = new WriteOperationContextUseCase(new MessagesOperationContextWording()).Handle(new WriteOperationContextQuery(page, Language.French)).Replace('\u202f', ' ');
        }
        catch (Exception refused) when (refused is ApiNotInCatalogueException or OperationNotFoundException)
        {
            refusals.Add(refused);
        }
    }

    private OperationPageViewModel Page() => page?.Operation ?? throw new InvalidOperationException("no operation was read");

    private List<IReadOnlyList<string>> Blocks() => MarkdownBlocks.Of(answer).Blocks;

    private List<string> Outside() => MarkdownBlocks.Of(answer).Outside;

    /// <summary>The catalogue the last pass kept, and the APIs whose owner team made them private.</summary>
    private sealed class Kept(InternalCatalogue catalogue, IEnumerable<string> privates) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(catalogue);

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of(privates.Select(name =>
            KeyValuePair.Create(new ApiName(name), VisibilityDecisions.Of([new VisibilityDecision(
                new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private),
                new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), Pass))])))));
    }
}
