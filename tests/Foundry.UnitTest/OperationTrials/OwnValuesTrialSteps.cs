using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

namespace Foundry.UnitTest.OperationTrials;

/// <summary>Bindings of own-values-trial.feature, on the use case: what the mock receives is read at its port.</summary>
[Binding]
[Scope(Tag = "own-values-trial")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class OwnValuesTrialSteps
{
    private const string Mock = "https://microcks.acme.internal/rest/acme-payments/2.3.0";
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly DateTimeOffset Pass = new(2027, 1, 6, 10, 0, 0, TimeSpan.Zero);
    private static readonly string[] Origins = ["dictionary"];

    private CatalogueSources kept = new();
    private readonly ReceivingMock mock = new();
    private CatalogueOperation operation = new(string.Empty, null, null, []);
    private ImportedExampleRequest? request;
    private string tried = "remboursement-nominal";
    private MockAnswerViewModel? answer;
    private Exception? refusal;

    [Given("^l'opération « (.+) » d'acme-payments, dont le contrat déclare la recherche « (.+) »$")]
    public void TheOperation(string key, string query) =>
        operation = new CatalogueOperation(key, "refunds.create", null, [Field("paymentId", "path"), .. query.Split(", ").Select(name => Field(name, "query")), Field("amount", "body")]);

    [Given("^son exemple relu « (.+) » :$")]
    public Task TheExample(string example, Table table)
    {
        request = new ImportedExampleRequest(operation.Key, example, "POST", table.Rows[0]["chemin"], table.Rows[0]["recherche"], new Dictionary<string, string> { ["Content-Type"] = "application/json" }, table.Rows[0]["corps"]);
        return KeepAsync(operation);
    }

    [Given("^son exemple non relu « (.+) » :$")]
    public Task AnExampleNobodyReviewed(string example, Table table)
    {
        tried = example;
        return TheExample(example, table);
    }

    [Given("^aucune opération d'acme-payments n'est encore décrite$")]
    public void NothingDescribed() => kept = new CatalogueSources();

    [Given("^l'API a aussi l'opération « (.+) »$")]
    public Task AnotherOperation(string key) => KeepAsync(new CatalogueOperation(key, "refunds.latest", null, []), operation);

    [Given(@"^le mock répond (\d+) « (.+) »$")]
    public void TheMockAnswers(int status, string body) => mock.Answer = new MockAnswer(status, "application/json", body);

    [When("^Karim essaie l'exemple sans rien changer$")]
    public Task TriesAsIs() => TryAsync(null);

    [When("^Karim essaie l'exemple avec le corps « (.+) »$")]
    public Task TriesWithBody(string body) => TryAsync(new TrialChanges(Address(), body));

    [When(@"^Karim essaie l'exemple avec un corps de (\d+) octets$")]
    public Task TriesWithALongBody(int bytes) => TryAsync(new TrialChanges(Address(), "é" + new string('x', bytes - 2)));

    [When(@"^Karim essaie l'exemple avec « ([\s\S]*) » pour « (.+) »$")]
    public Task TriesWithPath(string value, string name) =>
        TryAsync(new TrialChanges(new TrialAddressChanges(new Dictionary<string, string> { [name] = value }, null), null));

    [When("^Karim essaie l'exemple avec la recherche :$")]
    public Task TriesWithQuery(Table table) => TryAsync(new TrialChanges(Address([.. table.Rows.Select(row => new TrialParameter(row["nom"], row["valeur"]))]), null));

    [When("^Karim essaie l'exemple avec une recherche vide$")]
    public Task TriesWithoutQuery() => TryAsync(new TrialChanges(Address([]), null));

    [Then("^le mock reçoit « (\\S+) (.+) » avec le corps « (.+) »$")]
    public void TheMockReceives(string method, string address, string body)
    {
        Assert.Null(refusal);
        Assert.Equal((Mock + address, method, body), (mock.Received!.Value.Address, mock.Received.Value.Sent.Method, mock.Received.Value.Sent.Body));
        Assert.Equal(["Content-Type"], mock.Received.Value.Sent.Headers.Keys);
    }

    [Then(@"^Karim lit (\d+) « (.+) »$")]
    public void HeReads(int status, string body) => Assert.Equal(new MockAnswerViewModel(status, "application/json", body), answer);

    [Then("^le mock le reçoit entier$")]
    public void ReceivedWhole() => Assert.Equal(TrialChanges.LongestKibibytes * 1024 - 1, mock.Received!.Value.Sent.Body.Length);

    [Then("^Foundry refuse la valeur de « (.+) », et rien ne part$")]
    public void ValueRefused(string name)
    {
        Assert.Equal(name, Assert.IsType<TrialValueRefusedException>(refusal).Name);
        Assert.Null(mock.Received);
    }

    [Then("^Foundry le refuse, et rien ne part$")]
    public void BodyRefused()
    {
        Assert.IsType<TrialBodyTooLongException>(refusal);
        Assert.Null(mock.Received);
    }

    [Then("^Foundry ne propose pas cet exemple, et rien ne part$")]
    public void ExampleRefused()
    {
        Assert.IsType<ExampleNotTryableException>(refusal);
        Assert.Null(mock.Received);
    }

    [Then("^Foundry ne connaît pas l'opération, et rien ne part$")]
    public void OperationRefused()
    {
        Assert.IsType<OperationNotFoundException>(refusal);
        Assert.Null(mock.Received);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static TrialAddressChanges Address(IReadOnlyList<TrialParameter>? query = null) => new(new Dictionary<string, string>(), query);

    private static CatalogueField Field(string name, string place) =>
        new(name, place, new CatalogueFieldType("string", null, null, null), false, new CatalogueFieldRules([], null, null, null, null, null, null, null));

    private Task KeepAsync(params CatalogueOperation[] operations) =>
        kept.WriteAsync(Payments, new CatalogueOperationDescription(operations), new OperationsTraffic(Pass, []), [request!], Stop);

    private async Task TryAsync(TrialChanges? changes)
    {
        try
        {
            answer = await new TryExampleOnMockUseCase(Catalogue(), kept, new Uri("https://microcks.acme.internal"), mock, SignedInUser.MemberOf())
                .HandleAsync(new TryExampleOnMockQuery(Payments.Name, "refunds.create", tried) { Changes = changes }, Stop);
        }
        catch (Exception refused) when (refused is TrialValueRefusedException or TrialBodyTooLongException or ExampleNotTryableException or OperationNotFoundException)
        {
            refusal = refused;
        }
    }

    private KeptCatalogue Catalogue() => new(InternalCatalogue.Of(
        [
            new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null))).ExaminedAs(ApiExamples.Of(
            [
                new DeliveredApiExample(
                    new ExampleOfOperation(new OperationKey(operation.Key), "remboursement-nominal"),
                    new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), Origins.ToValueList()), new ExampleEndorsement(new ExampleReviewer("Inès", Pass.AddDays(-1)), Pass.AddHours(-12)))),
            ])),
        ],
        Pass));

    /// <summary>The mock, which keeps what it receives.</summary>
    private sealed class ReceivingMock : IMicrocksMocksGateway
    {
        public (string Address, MockRequest Sent)? Received { get; private set; }

        public MockAnswer Answer { get; set; } = new(201, "application/json", "{}");

        public Task<MockAnswer> SendAsync(MockCall call, MockRequest request, CancellationToken cancellationToken)
        {
            Received = (call.Address.AbsoluteUri, request);
            return Task.FromResult(Answer);
        }
    }
}
