using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using System.Security.Cryptography;
using System.Text;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The operations of each API kept in the directory the replicas share (EP-001-S04, FR-103): one document per API, read
/// back whole for the version it describes; nothing for another version, before the first pass, or for a document it
/// cannot read, the last told.
/// </summary>
public sealed class FileApiOperationsStoreTest : IDisposable
{
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");

    private static readonly CatalogueOperationDescription Described = new(
    [
        new CatalogueOperation("POST /refunds", "refunds.create", "remboursements",
        [
            new CatalogueField("amount", "body", new CatalogueFieldType("integer", null, null, "centimes"), true,
                new CatalogueFieldRules([], new CatalogueBound("1", false), new CatalogueBound("99999999", false), null, null, null, null, null)),
            new CatalogueField("currency", "body", new CatalogueFieldType("string", null, null, null), true,
                new CatalogueFieldRules(["EUR", "USD", "GBP"], null, null, null, null, null, null, null)),
        ]),
        new CatalogueOperation("GET /refunds", null, null, []),
    ]);

    /// <summary>The traffic counted of a pass that counted no call.</summary>
    private static readonly OperationsTraffic NoCount = new(new DateTimeOffset(2026, 12, 9, 8, 30, 0, TimeSpan.Zero), []);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-operations-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public void The_operations_written_by_a_pass_are_read_back_whole_in_a_document_of_their_own()
    {
        Store().Write(Payments, Described, NoCount);
        Store().Write(ApiIdentity.Of("../ledger export", "1.0.0"), new CatalogueOperationDescription([]), NoCount);

        var read = Store().Read(Payments);

        Assert.Equal(Text(Described), Text(read));
        Assert.Equal(new[] { FileName("../ledger export"), FileName("acme-payments") }.Order(StringComparer.Ordinal),
            Directory.EnumerateFiles(Path.Combine(directory, ".catalogue", "operations")).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.Empty(skipped);
    }

    [Fact]
    public void A_pass_replaces_the_operations_of_the_API()
    {
        Store().Write(Payments, Described, NoCount);
        Store().Write(ApiIdentity.Of("acme-payments", "2.4.0"), new CatalogueOperationDescription([]), NoCount);

        Assert.Empty(Assert.IsType<CatalogueOperationDescription>(Store().Read(ApiIdentity.Of("acme-payments", "2.4.0"))).Operations);
        Assert.Null(Store().Read(Payments));
    }

    [Fact]
    public void Before_the_first_pass_an_API_has_no_operations()
    {
        Assert.Null(Store().Read(Payments));
        Assert.Null(Store().TrafficOf(Payments));
    }

    [Fact]
    public void The_traffic_counted_by_a_pass_is_read_back_whole_for_the_version_it_counted()
    {
        var counted = new OperationsTraffic(new DateTimeOffset(2026, 12, 9, 8, 30, 0, TimeSpan.Zero),
        [
            new OperationTraffic("POST /refunds", 1284, [new FieldTraffic("amount", 1284), new FieldTraffic("currency", 0)]),
            new OperationTraffic("GET /refunds", 0, []),
        ]);
        Store().Write(Payments, Described, counted);

        var read = Assert.IsType<OperationsTraffic>(Store().TrafficOf(Payments));

        Assert.Equal(counted.CountedAt, read.CountedAt);
        Assert.Equal(
            ["POST /refunds 1284: amount 1284, currency 0", "GET /refunds 0: "],
            read.Operations.Select(operation => $"{operation.Key} {operation.Calls}: " + string.Join(", ", operation.Fields.Select(field => $"{field.Name} {field.Calls}"))));
        Assert.Null(Store().TrafficOf(ApiIdentity.Of("acme-payments", "2.4.0")));
    }

    [Fact]
    public void A_document_written_before_the_counts_were_kept_reads_its_operations_and_no_traffic()
    {
        Directory.CreateDirectory(Path.Combine(directory, ".catalogue", "operations"));
        File.WriteAllText(Path.Combine(directory, ".catalogue", "operations", FileName("acme-payments")),
            "{\"name\":\"acme-payments\",\"version\":\"2.3.0\",\"operations\":{\"operations\":[]}}");

        Assert.Empty(Assert.IsType<CatalogueOperationDescription>(Store().Read(Payments)).Operations);
        Assert.Null(Store().TrafficOf(Payments));
        Assert.Empty(skipped);
    }

    [Fact]
    public void A_document_of_another_name_counts_as_none()
    {
        Store().Write(Payments, Described, NoCount);
        File.Move(Path.Combine(directory, ".catalogue", "operations", FileName("acme-payments")),
            Path.Combine(directory, ".catalogue", "operations", FileName("acme-billing")));

        Assert.Null(Store().Read(ApiIdentity.Of("acme-billing", "2.3.0")));
        Assert.Empty(skipped);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{\"name\":\"acme-payments\",\"version\":\"2.3.0\"}")]
    public void A_document_that_cannot_be_read_counts_as_none_and_is_told(string content)
    {
        Directory.CreateDirectory(Path.Combine(directory, ".catalogue", "operations"));
        File.WriteAllText(Path.Combine(directory, ".catalogue", "operations", FileName("acme-payments")), content);

        Assert.Null(Store().Read(Payments));
        Assert.Single(skipped);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{\"name\":\"acme-payments\",\"version\":\"2.3.0\"}")]
    public async Task A_document_that_cannot_be_read_counts_as_none_and_is_told_by_the_asynchronous_reading(string content)
    {
        Directory.CreateDirectory(Path.Combine(directory, ".catalogue", "operations"));
        File.WriteAllText(Path.Combine(directory, ".catalogue", "operations", FileName("acme-payments")), content);

        Assert.Null(await Store().ReadAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Single(skipped);
    }

    private static string FileName(string name) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(name))) + ".json";

    /// <summary>The description as text, its lists compared by their content.</summary>
    private static string Text(CatalogueOperationDescription? description) => description is null ? "none" : string.Join(" | ", description.Operations.Select(operation =>
        $"{operation.Key} {operation.Id} {operation.Group}: " + string.Join(", ", operation.Fields.Select(field =>
            $"{field.Name} {field.Place} {field.Type} {field.Required} [{string.Join(" ", field.Rules.Values)}] {field.Rules with { Values = [] }}"))));

    private FileApiOperationsStore Store() => new(directory, skipped.Add);
}
