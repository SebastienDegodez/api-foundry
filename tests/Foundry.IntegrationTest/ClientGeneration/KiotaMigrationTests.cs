using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// What each breaking change touches of the code the Kiota of the PATH writes (FR-505): two versions of one contract, their
/// changes as <c>diff.classifier v1</c> gives them, and the types and members Foundry looks for in what the compiler refuses.
/// </summary>
public sealed class KiotaMigrationTests : IDisposable
{
    private const string Before = """
        openapi: 3.0.3
        info: { title: shop, version: 1.0.0 }
        paths:
          /carts:
            get:
              operationId: carts.list
              parameters:
                - { name: page-size, in: query, schema: { type: integer } }
                - { name: X-Trace, in: header, schema: { type: string } }
              responses:
                "200": { description: ok, content: { application/json: { schema: { type: array, items: { $ref: "#/components/schemas/Cart" } } } } }
            post:
              operationId: carts.create
              requestBody: { required: true, content: { application/json: { schema: { $ref: "#/components/schemas/NewCart" } } } }
              responses:
                "201": { description: ok, content: { application/json: { schema: { $ref: "#/components/schemas/Cart" } } } }
                "409": { description: no, content: { application/json: { schema: { $ref: "#/components/schemas/Conflict" } } } }
          /carts/{cart-id}/lines/{lineId}:
            parameters:
              - { name: cart-id, in: path, required: true, schema: { type: string } }
              - { name: lineId, in: path, required: true, schema: { type: string } }
            delete:
              operationId: lines.delete
              responses: { "204": { description: ok } }
        components:
          schemas:
            Named: { type: object, properties: { display-name: { type: string } } }
            Cart:
              allOf:
                - { $ref: "#/components/schemas/Named" }
                - type: object
                  properties:
                    owner: { $ref: "#/components/schemas/Owner" }
                    state: { type: string, enum: [open, "in-payment", closed] }
            Owner: { type: object, properties: { e-mail: { type: string }, address: { $ref: "#/components/schemas/Address" } } }
            Address: { type: object, properties: { city: { type: string } } }
            NewCart: { type: object, properties: { owner: { $ref: "#/components/schemas/NewOwner" } } }
            NewOwner: { type: object, properties: { e-mail: { type: string } } }
            Conflict: { type: object, properties: { code: { type: string } } }
        """;

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-kiota-migration-");

    public void Dispose() => folder.Delete(recursive: true);

    [Theory]
    [InlineData("a parameter of the query", "- { name: page-size, in: query, schema: { type: integer } }", "", "query/page-size parameter: CartsRequestBuilderGetQueryParameters.PageSize")]
    [InlineData("a header", "- { name: X-Trace, in: header, schema: { type: string } }", "", "header/X-Trace parameter: ")]
    [InlineData("a value of an enumeration", "\"in-payment\", ", "", "body/state enum-value: Cart_state.InPayment", "body/[]/state enum-value: Cart_state.InPayment")]
    [InlineData("a field of an inherited type", "display-name: { type: string }", "nickname: { type: string }", "body/display-name property: Named.DisplayName", "body/[]/display-name property: Named.DisplayName")]
    [InlineData("a nested field and the type it alone led to", ", address: { $ref: \"#/components/schemas/Address\" }", "", "body/owner/address property: Owner.Address, Address.", "body/[]/owner/address property: Owner.Address, Address.")]
    [InlineData("a nested field newly required", "NewOwner: { type: object, ", "NewOwner: { type: object, required: [e-mail], ", "body/owner/e-mail required: NewOwner.EMail")]
    [InlineData("a field of an error", "Conflict: { type: object, properties: { code: { type: string } } }", "Conflict: { type: object, properties: { code: { type: integer } } }", "body/code type: Conflict.Code")]
    public async Task Each_change_leads_to_the_members_Kiota_wrote_for_it(string change, string old, string changed, params string[] expected)
    {
        Assert.Contains(old, Indented(Before), StringComparison.Ordinal);

        var (migration, breaking) = await MigratedAsync(Before, Indented(Before).Replace(old, changed, StringComparison.Ordinal));

        Assert.True(breaking.Any(), change);
        Assert.Equal(expected.Order(StringComparer.Ordinal), breaking.Select(broken => Written(migration.TraceOf(broken))).Distinct().Order(StringComparer.Ordinal));
    }

    // What a guide can add to a call or remove from it: a field of the body or a parameter of the query, by the full name of its type.
    [Theory]
    [InlineData("- { name: page-size, in: query, schema: { type: integer } }", "", "Shop.Carts.CartsRequestBuilderGetQueryParameters.PageSize")]
    [InlineData("NewOwner: { type: object, ", "NewOwner: { type: object, required: [e-mail], ", "Shop.Models.NewOwner.EMail")]
    [InlineData("- { name: X-Trace, in: header, schema: { type: string } }", "", null)]
    [InlineData("\"in-payment\", ", "", null)]
    public async Task Only_a_member_of_the_request_is_one_a_guide_changes(string old, string changed, string? expected)
    {
        var (migration, breaking) = await MigratedAsync(Before, Indented(Before).Replace(old, changed, StringComparison.Ordinal));

        Assert.All(breaking, change => Assert.Equal(expected, migration.MemberOf(change) is { } member ? member.Type + "." + member.Member : null));
        Assert.NotEmpty(breaking);
    }

    // Optional or not, in the body or in the query: each may be the new name of a member gone.
    [Fact]
    public async Task What_a_version_adds_to_the_client_is_read_from_its_types()
    {
        var target = Indented(Before).Replace("name: page-size", "name: limit", StringComparison.Ordinal).Replace("Address: { type: object, properties: { city", "Address: { type: object, properties: { town: { type: string }, city", StringComparison.Ordinal);

        var (migration, _) = await MigratedAsync(Before, target);

        Assert.Equal([("Shop.Carts.CartsRequestBuilderGetQueryParameters", "Limit"), ("Shop.Models.Address", "Town")], migration.Added().OrderBy(added => added.Type, StringComparer.Ordinal));
    }

    // The builders that only led to the operation are gone with it: the property and the indexer above them are where the code breaks.
    [Fact]
    public async Task An_operation_gone_leads_to_its_method_and_to_what_led_to_it()
    {
        var (migration, breaking) = await MigratedAsync(Before, Before[..Before.IndexOf("  /carts/{cart-id}", StringComparison.Ordinal)] + Before[Before.IndexOf("components:", StringComparison.Ordinal)..]);

        var symbols = migration.TraceOf(Assert.Single(breaking)).Symbols;

        Assert.Contains(symbols, symbol => symbol.Member == "DeleteAsync");
        Assert.Contains(symbols, symbol => symbol.Type == "CartsRequestBuilder");
    }

    // The client the consumer is compiled against is the new one: what is gone is marked, what is required is said so, Kiota's own code gives it.
    [Fact]
    public async Task The_client_compiled_marks_what_is_gone_and_requires_what_the_contract_does()
    {
        var target = Indented(Before).Replace(", address: { $ref: \"#/components/schemas/Address\" }", "", StringComparison.Ordinal).Replace("NewOwner: { type: object, ", "NewOwner: { type: object, required: [e-mail], ", StringComparison.Ordinal);

        var (migration, breaking) = await MigratedAsync(Before, target);
        var files = migration.Files(breaking);

        Assert.Contains("[global::System.Diagnostics.CodeAnalysis.Experimental(\"" + KiotaMigration.Absent + "\")]", files[Path.Combine("Models", "Address.cs")], StringComparison.Ordinal);
        Assert.DoesNotContain("Experimental", files[Path.Combine("Models", "Owner.cs")], StringComparison.Ordinal);
        Assert.DoesNotContain("required", files[Path.Combine("Models", "Owner.cs")], StringComparison.Ordinal);
        var required = files[Path.Combine("Models", "NewOwner.cs")];
        Assert.Matches(@"public required string\?? EMail \{ get; set; \}", required);
        Assert.DoesNotMatch(@"new global::[\w.]+NewOwner\(\)(?! \{ EMail = default! \})", required);
    }

    private static string Written(ChangeTrace trace) => string.Join('/', trace.Change.Place.Part.Location) + " " + trace.Change.What.Fact.Kind + ": "
        + string.Join(", ", trace.Symbols.Select(symbol => symbol.Type + "." + symbol.Member));

    private static string Indented(string contract) => contract.ReplaceLineEndings("\n");

    private async Task<(KiotaMigration Migration, ClassifiedChanges Breaking)> MigratedAsync(string before, string after)
    {
        var classified = await new ContractCompatibilities(new YamlContractShapes()).ClassifyAsync(before, after, TestContext.Current.CancellationToken);
        var changes = new ClassifiedChanges(classified.Changes.Select(change => new ClassifiedChange(
            new ChangedPlace(new MigratedOperation(change.Operation, OperationAddress.Of(change.Operation)), new ChangedPart(change.Part, change.Location.ToValueList())),
            new ClassifiedFact(new ChangedFact(change.Kind, change.Value), new ChangeRuling(change.Sign, change.Verdict)))));
        return (new KiotaMigration(await WrittenAsync("1.0.0", before), await WrittenAsync("2.0.0", after)), changes.Breaking(GenerationFilters.None));
    }

    private async Task<KiotaCode> WrittenAsync(string version, string content)
    {
        var repository = folder.CreateSubdirectory(Guid.NewGuid().ToString("N")).FullName;
        var plan = new ApiClientPlanViewModel(ApiIdentity.Of("shop", version), content, ClientLanguage.CSharp.Value, "ShopClient", "Shop", "src/Generated/Shop", ClientGenerateTests.Pinned())
        {
            ContractFile = "src/Generated/Shop-" + version + ".openapi.yaml",
        };
        await ClientGenerationModule.GenerateAsync(plan, new KiotaOnPath(ClientGenerateTests.MachinePath()), repository, TestContext.Current.CancellationToken);
        return await KiotaCode.ReadAsync(Path.Combine(repository, plan.Folder), TestContext.Current.CancellationToken);
    }
}
