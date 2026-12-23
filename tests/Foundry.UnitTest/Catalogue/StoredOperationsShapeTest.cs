using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The persisted shape of the operations of an API (FR-103): the document the file and SQLite stores write through the
/// source-generated JSON of <c>StoredOperationsJson</c>, pinned by a fixture written by the store before the catalogue owned
/// its records. An existing file or row must keep loading, and writing the same operations must give the same bytes, the
/// traffic counted of them (EP-001-S11) added after them, names and numbers only, then the requests of the reviewed examples
/// (EP-001-S08).
/// </summary>
public sealed class StoredOperationsShapeTest : IDisposable
{
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly string[] ExpectedValues = ["A1", "B2"];

    private static readonly string Fixture = Path.Combine(AppContext.BaseDirectory, "Catalogue", "stored-operations", "acme-payments-2.3.0.json");

    internal static readonly CatalogueOperationDescription Described = new(
    [
        new CatalogueOperation("POST /refunds", "refunds.create", "remboursements",
        [
            new CatalogueField("amount", "body", new CatalogueFieldType("integer", null, "int64", "centimes"), true,
                new CatalogueFieldRules([], new CatalogueBound("1", false), new CatalogueBound("99999999", true), null, null, null, null, null)),
            new CatalogueField("lines[].sku", "body", new CatalogueFieldType("array", "string", null, null), true,
                new CatalogueFieldRules(["A1", "B2"], null, null, 1, 12, "^[A-Z0-9]+$", 1, 5)),
            new CatalogueField("customer.email", "body", new CatalogueFieldType("string", null, "email", null), false,
                new CatalogueFieldRules([], null, null, null, null, null, null, null)),
            new CatalogueField("note", "query", new CatalogueFieldType(null, null, null, null), false,
                new CatalogueFieldRules([], null, null, null, null, null, null, null)),
        ]),
        new CatalogueOperation("GET /health", null, null, []),
    ]);

    private static readonly OperationsTraffic Counted = new(new DateTimeOffset(2026, 12, 9, 8, 30, 0, TimeSpan.Zero),
        [new OperationTraffic("POST /refunds", 1284, [new FieldTraffic("amount", 1102)]) { Consumers = [new ConsumerTraffic("checkout-service", 1244)] }]);

    /// <summary>The request of the reviewed example « remboursement-nominal », kept beside the operations (EP-001-S08).</summary>
    private static readonly IReadOnlyList<ImportedExampleRequest> Requested =
    [
        new("POST /refunds", "remboursement-nominal", "POST", "/refunds", string.Empty,
            new Dictionary<string, string> { ["Content-Type"] = "application/json" }, """{"amount":4990}"""),
    ];

    /// <summary>The fixture, then the traffic counted of its operations, then the requests of its reviewed examples, the last members of the document.</summary>
    private static readonly string WithTraffic = File.ReadAllText(Fixture, Encoding.UTF8)[..^1]
        + ",\"traffic\":{\"countedAt\":\"2026-12-09T08:30:00+00:00\",\"operations\":[{\"key\":\"POST /refunds\",\"calls\":1284,\"fields\":[{\"name\":\"amount\",\"calls\":1102}],"
        + "\"consumers\":[{\"service\":\"checkout-service\",\"calls\":1244}]}]},"
        + "\"requests\":[{\"operation\":\"POST /refunds\",\"example\":\"remboursement-nominal\",\"method\":\"POST\",\"path\":\"/refunds\",\"query\":\"\","
        + "\"headers\":{\"Content-Type\":\"application/json\"},\"body\":\"{\\u0022amount\\u0022:4990}\"}]}";

    /// <summary>The same document as a pass wrote it before the callers were counted (FR-303): no consumers.</summary>
    private static readonly string WithTrafficBeforeConsumers = File.ReadAllText(Fixture, Encoding.UTF8)[..^1]
        + ",\"traffic\":{\"countedAt\":\"2026-12-09T08:30:00+00:00\",\"operations\":[{\"key\":\"POST /refunds\",\"calls\":1284,\"fields\":[{\"name\":\"amount\",\"calls\":1102}]}]}}";

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-stored-operations-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(directory, recursive: true);
    }

    [Fact]
    public async Task A_document_written_before_the_records_moved_is_read_whole()
    {
        var folder = Path.Combine(directory, ".catalogue", "operations");
        Directory.CreateDirectory(folder);
        File.Copy(Fixture, Path.Combine(folder, FileName("acme-payments")));

        var read = (await new FileApiOperationsStore(directory, skipped.Add).ReadAsync(Payments, TestContext.Current.CancellationToken));

        Assert.Empty(skipped);
        Assert.NotNull(read);
        Assert.Null((await new FileApiOperationsStore(directory, skipped.Add).TrafficOfAsync(Payments, TestContext.Current.CancellationToken)));
        Assert.Empty(await new FileApiOperationsStore(directory, skipped.Add).ExampleRequestsOfAsync(Payments, TestContext.Current.CancellationToken));
        var refunds = Assert.Single(read.Operations, operation => operation.Key == "POST /refunds");
        Assert.Equal("refunds.create", refunds.Id);
        Assert.Equal("refunds.create", refunds.Name);
        Assert.Equal("remboursements", refunds.Group);
        Assert.Equal(4, refunds.Fields.Count);
        Assert.Equal("int64", refunds.Fields[0].Type.Format);
        Assert.Equal("1", refunds.Fields[0].Rules.Minimum?.Value);
        Assert.True(refunds.Fields[0].Rules.Maximum?.Exclusive);
        Assert.Equal(ExpectedValues, refunds.Fields[1].Rules.Values);
        Assert.Equal("^[A-Z0-9]+$", refunds.Fields[1].Rules.Pattern);
        Assert.Null(refunds.Fields[3].Type.Kind);
        var health = Assert.Single(read.Operations, operation => operation.Key == "GET /health");
        Assert.Null(health.Id);
        Assert.Empty(health.Fields);
    }

    [Fact]
    public async Task Writing_the_same_operations_gives_the_fixture_bytes()
    {
        await new FileApiOperationsStore(directory, skipped.Add).WriteAsync(Payments, Described, Counted, Requested, TestContext.Current.CancellationToken);

        var written = File.ReadAllText(Path.Combine(directory, ".catalogue", "operations", FileName("acme-payments")), Encoding.UTF8);
        Assert.Equal(WithTraffic, written);
    }

    [Fact]
    public async Task The_response_of_a_reviewed_example_is_kept_after_its_request_and_read_back()
    {
        var store = new FileApiOperationsStore(directory, skipped.Add);
        IReadOnlyList<ImportedExampleRequest> answered = [Requested[0] with { Response = new ImportedExampleResponse("201", """{"id":"rf_1042"}""") }];

        await store.WriteAsync(Payments, Described, Counted, answered, TestContext.Current.CancellationToken);

        var written = File.ReadAllText(Path.Combine(directory, ".catalogue", "operations", FileName("acme-payments")), Encoding.UTF8);
        Assert.EndsWith(",\"body\":\"{\\u0022amount\\u0022:4990}\",\"response\":{\"status\":\"201\",\"body\":\"{\\u0022id\\u0022:\\u0022rf_1042\\u0022}\"}}]}", written, StringComparison.Ordinal);
        Assert.Equal(new ImportedExampleResponse("201", """{"id":"rf_1042"}"""),
            Assert.Single(await store.ExampleRequestsOfAsync(Payments, TestContext.Current.CancellationToken)).Response);
    }

    [Fact]
    public async Task The_fields_of_the_responses_are_written_last_and_read_apart_from_the_operations()
    {
        var store = new FileApiOperationsStore(directory, skipped.Add);

        await store.WriteAsync(Payments, Described with { Answers = [new CatalogueAnswer("POST /refunds", "201", ["id", "lines[].sku"])] }, Counted, Requested, TestContext.Current.CancellationToken);

        var written = File.ReadAllText(Path.Combine(directory, ".catalogue", "operations", FileName("acme-payments")), Encoding.UTF8);
        Assert.EndsWith(""","answers":[{"operation":"POST /refunds","status":"201","fields":["id","lines[].sku"]}]}""", written, StringComparison.Ordinal);
        Assert.Empty((await store.ReadAsync(Payments, TestContext.Current.CancellationToken))!.Answers);
        var answer = Assert.Single(await store.AnswersOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(("POST /refunds", "201", "id, lines[].sku"), (answer.Operation, answer.Status, string.Join(", ", answer.Fields)));
        Assert.Empty(await store.AnswersOfAsync(ApiIdentity.Of("acme-payments", "2.4.0"), TestContext.Current.CancellationToken));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task A_document_without_the_fields_of_the_responses_has_none()
    {
        var store = new FileApiOperationsStore(directory, skipped.Add);

        await store.WriteAsync(Payments, Described, Counted, Requested, TestContext.Current.CancellationToken);

        Assert.DoesNotContain("answers", File.ReadAllText(Path.Combine(directory, ".catalogue", "operations", FileName("acme-payments")), Encoding.UTF8), StringComparison.Ordinal);
        Assert.Empty(await store.AnswersOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task A_document_written_before_the_callers_were_counted_reads_every_call_as_of_no_named_caller()
    {
        var folder = Path.Combine(directory, ".catalogue", "operations");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, FileName("acme-payments")), WithTrafficBeforeConsumers);

        var refunds = (await new FileApiOperationsStore(directory, skipped.Add).TrafficOfAsync(Payments, TestContext.Current.CancellationToken))?.Of("POST /refunds");

        Assert.Equal([], skipped);
        Assert.NotNull(refunds);
        Assert.Equal((0, 1284), (refunds.Consumers.Count, refunds.Unidentified()));
    }

    [Fact]
    public async Task The_SQLite_row_holds_the_fixture_document()
    {
        var database = new SqliteStateDatabase(SqliteSchema.AppliedIn(directory));
        var store = new SqliteApiOperationsStore(database, skipped.Add);

        await store.WriteAsync(Payments, Described, Counted, Requested, TestContext.Current.CancellationToken);

        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT document FROM api_operations WHERE api = 'acme-payments'";
        Assert.Equal(WithTraffic, (string?)command.ExecuteScalar());
        Assert.Equal(2, (await store.ReadAsync(Payments, TestContext.Current.CancellationToken))?.Operations.Count);
        Assert.Equal("remboursement-nominal", Assert.Single(await store.ExampleRequestsOfAsync(Payments, TestContext.Current.CancellationToken)).Example);
        Assert.Empty(skipped);
    }

    private static string FileName(string name) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(name))) + ".json";
}
