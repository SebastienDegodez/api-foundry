using System.Net;
using System.Net.Sockets;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.DesignAdapters;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// An edited value against the schema of the contract at its path (E5.5): the request body member by member, the response
/// of the example's status, a path parameter, an item of a list; each constraint named with what the schema allows. The rows
/// of AC-01 to AC-03 of « Éditer un exemple avec validation du schéma en direct » come first.
/// </summary>
[Collection(HostileContracts.Name)]
public sealed class ContractValueConformanceTests : IDisposable
{
    private const string Contract = """
        openapi: 3.0.3
        info: {title: API Pastry, version: "2.0"}
        paths:
          /pastry/{name}:
            parameters:
              - {name: name, in: path, required: true, schema: {type: string, minLength: 2}}
            patch:
              requestBody:
                required: true
                content:
                  application/json:
                    schema: {$ref: "#/components/schemas/Order"}
              responses:
                "200":
                  description: changed
                  content:
                    application/json:
                      schema: {$ref: "#/components/schemas/Order"}
                "4XX":
                  description: refused
                  content:
                    application/json:
                      schema:
                        type: object
                        properties:
                          code: {type: integer}
                default:
                  description: failed
                  content:
                    application/json:
                      schema:
                        type: object
                        properties:
                          reason: {type: string, enum: [timeout]}
        components:
          schemas:
            Order:
              type: object
              required: [name, price, customer]
              properties:
                name: {type: string}
                price: {type: number, minimum: 0.01, maximum: 999.99, example: 4.4}
                quantity: {type: integer, format: int32, x-unit: pieces}
                description: {type: string}
                size: {type: string, enum: [S, M, L]}
                code: {type: string, pattern: "^[A-Z]{3}$"}
                note: {type: string, nullable: true}
                tags:
                  type: array
                  items: {type: string, maxLength: 5}
                customer:
                  type: object
                  required: [email]
                  properties:
                    email: {type: string, format: email}
                    phone: {type: string}
                label: {type: string, enum: [example, title, description]}
                pet:
                  oneOf:
                    - type: object
                      properties:
                        name: {type: string, maxLength: 3}
                box:
                  anyOf:
                    - type: object
                      required: [width]
                      properties:
                        width: {type: integer, minimum: 1}
        """;

    private const string Contract31 = """
        openapi: 3.1.0
        info: {title: API Pastry, version: "2.0"}
        paths:
          /pastry/{name}:
            patch:
              requestBody:
                required: true
                content:
                  application/json:
                    schema: {$ref: "#/components/schemas/Order"}
              responses:
                "200": {description: changed}
        components:
          schemas:
            Named:
              type: object
              required: [name]
              properties:
                name: {type: string}
            Order:
              allOf:
                - $ref: "#/components/schemas/Named"
                - type: object
                  properties:
                    price: {type: number, exclusiveMinimum: 0}
                    size: {type: string, enum: [S, M, L]}
                    note: {type: [string, "null"]}
                    code: {type: string, minLength: 2}
        """;

    private const string Examples = """
        apiVersion: mocks.microcks.io/v1alpha1
        kind: APIExamples
        operations:
          PATCH /pastry/{name}:
            not found:
              response:
                status: "404"
            server error:
              response:
                status: "500"
            no status:
              response:
                status: ""
            with tags:
              request:
                body:
                  tags: [eclair]
        """;

    private const string LocalPointers = """
        openapi: 3.1.0
        info: {title: API Pastry, version: "2.0"}
        paths:
          /pastry/{name}:
            patch:
              requestBody:
                content:
                  application/json:
                    schema:
                      $defs:
                        Small: {type: string, maxLength: 3}
                      type: object
                      properties:
                        size: {type: string, enum: [S, M, L]}
                        code: {$ref: "#/$defs/Small"}
              responses:
                "200":
                  description: changed
                  content:
                    application/json:
                      schema: {$ref: "#/paths/~1pastry~1{name}/patch/requestBody/content/application~1json/schema"}
        """;

    private static readonly ReviewItemKey PriceAtMinimum = Key("Price at minimum");

    private readonly ContractValueConformance conformance = new();
    private readonly TcpListener server = new(IPAddress.Loopback, 0);
    private int connections;

    public ContractValueConformanceTests()
    {
        server.Start();
        _ = Accept();
    }

    [Theory]
    // AC-01: price changed from 0.01 to 0.10, the validation is green
    [InlineData("request.body.price", "0.10", null, "")]
    // AC-02: size set to XL, outside the enum S, M, L
    [InlineData("request.body.size", "XL", ConformanceReason.OutOfEnum, "S, M, L")]
    // AC-03: a required field emptied
    [InlineData("request.body.customer.email", "", ConformanceReason.RequiredField, "")]
    [InlineData("request.body.name", "   ", ConformanceReason.RequiredField, "")]
    [InlineData("request.parameters.name", "", ConformanceReason.RequiredField, "")]
    [InlineData("request.body.description", "", ConformanceReason.EmptyValue, "")]
    [InlineData("request.body.customer.phone", "", ConformanceReason.EmptyValue, "")]
    [InlineData("request.body.size", "\"M\"", null, "")]
    [InlineData("request.body.price", "cheap", ConformanceReason.WrongType, "number")]
    [InlineData("request.body.price", "0.001", ConformanceReason.BelowMinimum, "0.01")]
    [InlineData("request.body.price", "1000", ConformanceReason.AboveMaximum, "999.99")]
    [InlineData("request.body.quantity", "12", null, "")]
    [InlineData("request.parameters.name", "E", ConformanceReason.TooShort, "2")]
    [InlineData("request.body.tags[0]", "eclair", ConformanceReason.TooLong, "5")]
    [InlineData("request.body.code", "ab", ConformanceReason.PatternMismatch, "^[A-Z]{3}$")]
    [InlineData("request.body.customer.email", "not-an-email", ConformanceReason.FormatMismatch, "email")]
    [InlineData("request.body.note", "null", null, "")]
    [InlineData("request.body.flavour", "vanilla", null, "")]
    [InlineData("response.body.size", "XL", ConformanceReason.OutOfEnum, "S, M, L")]
    [InlineData("request.body.label", "title", null, "")]
    [InlineData("request.body.label", "name", ConformanceReason.OutOfEnum, "example, title, description")]
    [InlineData("request.body.pet.name", "abcdef", ConformanceReason.TooLong, "3")]
    [InlineData("request.body.pet.name", "abc", null, "")]
    [InlineData("request.body.box.width", "0", ConformanceReason.BelowMinimum, "1")]
    [InlineData("request.body.box.width", "", ConformanceReason.RequiredField, "")]
    public void HoldsTheValueAgainstTheSchemaAtItsPath(string path, string value, ConformanceReason? reason, string detail)
    {
        Assert.Equal(Expected(reason, detail), conformance.Judge(Delivery(Contract), PriceAtMinimum, new ValueEdit(path, value)));
    }

    [Theory]
    [InlineData("{\"email\": 5}", ConformanceReason.WrongType, "string", "email")]
    [InlineData("{}", ConformanceReason.RequiredField, "", "email")]
    public void NamesWhereUnderAnObjectTypedAsJsonTheConstraintBroke(string value, ConformanceReason reason, string allowed, string location)
    {
        Assert.Equal(
            new ConformanceFindings([new ConformanceFinding(reason, allowed, location)]),
            conformance.Judge(Delivery(Contract), PriceAtMinimum, new ValueEdit("request.body.customer", value)));
    }

    [Theory]
    [InlineData("not found", "response.body.code", "12", null, "")]
    [InlineData("not found", "response.body.code", "many", ConformanceReason.WrongType, "integer")]
    [InlineData("server error", "response.body.reason", "timeout", null, "")]
    [InlineData("server error", "response.body.reason", "crash", ConformanceReason.OutOfEnum, "timeout")]
    [InlineData("no status", "response.body.size", "XL", ConformanceReason.OutOfEnum, "S, M, L")]
    public void ReadsTheResponseOfTheStatusOfTheExampleThenItsRangeThenTheDefault(string item, string path, string value, ConformanceReason? reason, string detail)
    {
        Assert.Equal(Expected(reason, detail), conformance.Judge(Delivery(Contract), Key(item), new ValueEdit(path, value)));
    }

    [Theory]
    [InlineData("request.body.price", "0.10", null, "")]
    [InlineData("request.body.price", "cheap", ConformanceReason.WrongType, "number")]
    [InlineData("request.body.price", "0", ConformanceReason.BelowMinimum, "0")]
    [InlineData("request.body.size", "XL", ConformanceReason.OutOfEnum, "S, M, L")]
    [InlineData("request.body.note", "null", null, "")]
    [InlineData("request.body.code", "A", ConformanceReason.TooShort, "2")]
    [InlineData("request.body.name", "", ConformanceReason.RequiredField, "")]
    public void HoldsTheValueAgainstAnOpenApi31Schema(string path, string value, ConformanceReason? reason, string detail)
    {
        Assert.Equal(Expected(reason, detail), conformance.Judge(Delivery(Contract31), PriceAtMinimum, new ValueEdit(path, value)));
    }

    [Theory]
    [InlineData("XL", null)]
    [InlineData("", ConformanceReason.EmptyValue)]
    public void WithoutContractOnlyAnEmptiedValueIsRefused(string value, ConformanceReason? reason)
    {
        Assert.Equal(Expected(reason, ""), conformance.Judge(Delivery(null), PriceAtMinimum, new ValueEdit("request.body.size", value)));
    }

    [Fact]
    public void AContractReferringToAnotherDocumentRefusesTheValueItCannotCheck()
    {
        var external = Contract.Replace("schema: {$ref: \"#/components/schemas/Order\"}", "schema: {$ref: \"http://127.0.0.1:9/order.json\"}", StringComparison.Ordinal);

        Assert.Equal(
            Expected(ConformanceReason.ExternalReference, "http://127.0.0.1:9/order.json"),
            conformance.Judge(Delivery(external), PriceAtMinimum, new ValueEdit("request.body.size", "\"M\"")));
        Assert.Equal(Expected(ConformanceReason.EmptyValue, ""), conformance.Judge(Delivery("[: no yaml"), PriceAtMinimum, new ValueEdit("request.body.size", "")));
    }

    [Fact]
    public void AContractIsReadAgainWhenItChanges()
    {
        var narrowed = Contract.Replace("enum: [S, M, L]", "enum: [S, M]", StringComparison.Ordinal);

        conformance.Judge(Delivery(Contract), PriceAtMinimum, new ValueEdit("request.body.size", "L"));

        Assert.Equal(Expected(ConformanceReason.OutOfEnum, "S, M"), conformance.Judge(Delivery(narrowed), PriceAtMinimum, new ValueEdit("request.body.size", "L")));
    }

    [Theory]
    [InlineData("response.body.size", "XL", ConformanceReason.OutOfEnum, "S, M, L")]
    [InlineData("response.body.size", "M", null, "")]
    [InlineData("request.body.code", "abcdef", ConformanceReason.TooLong, "3")]
    [InlineData("request.body.code", "abc", null, "")]
    public void FollowsEveryReferenceInsideTheContract(string path, string value, ConformanceReason? reason, string detail)
    {
        Assert.Equal(Expected(reason, detail), conformance.Judge(Delivery(LocalPointers), PriceAtMinimum, new ValueEdit(path, value)));
    }

    [Fact]
    public void APatternTheValidatorCannotReadIsAFindingNotAFailure()
    {
        var broken = Contract.Replace("pattern: \"^[A-Z]{3}$\"", "pattern: \"^[A-Z\"", StringComparison.Ordinal);

        Assert.Equal(
            Expected(ConformanceReason.OutOfContract, "pattern"),
            conformance.Judge(Delivery(broken), PriceAtMinimum, new ValueEdit("request.body.code", "ab")));
    }

    [Fact]
    public void AValueAsDeepAsAllowedUnderALongPathIsAFindingNotAFailure()
    {
        var deep = new string('[', 99) + "1" + new string(']', 99);

        var findings = conformance.Judge(Delivery(Contract), PriceAtMinimum, new ValueEdit("request.body.a.b.c.d.e.f.g.h.i.j", deep));

        Assert.Equal(Expected(ConformanceReason.OutOfContract, "depth"), findings);
    }

    [Theory]
    [InlineData("request.body.tags[500]")]
    [InlineData("request.body.tags[1]")]
    [InlineData("request.body.tags.name")]
    [InlineData("request.body.tags[0].name")]
    public void AValueTheExampleCannotHoldIsRefusedAsTheCorrectionWouldBe(string path)
    {
        var refused = Assert.Throws<CorrectedPathNotWritableException>(
            () => conformance.Judge(Delivery(Contract), Key("with tags"), new ValueEdit(path, "\"x\"")));

        Assert.Equal(path, refused.Path);
    }

    [Fact]
    public void AValueTheExampleCanHoldIsJudged()
    {
        Assert.Equal(
            Expected(ConformanceReason.TooLong, "5"),
            conformance.Judge(Delivery(Contract), Key("with tags"), new ValueEdit("request.body.tags[0]", "religieuse")));
    }

    [Fact]
    public void AReferenceThatIsNoTextIsNoReferenceLeavingTheContract()
    {
        var odd = Contract.Replace("schema: {$ref: \"#/components/schemas/Order\"}", "schema: {$ref: [a, b]}", StringComparison.Ordinal);

        Assert.Equal(ConformanceFindings.None(), conformance.Judge(Delivery(odd), PriceAtMinimum, new ValueEdit("request.body.size", "\"M\"")));
    }

    // Refused before any proposal: met here all the same, it is read as any text that is no contract.
    [Fact]
    public void AGraphQlSchemaTooLargeIsReadAsNoContract()
    {
        var schema = "# microcksId: API Pastry : 2.0\ntype Query { " + string.Join(' ', Enumerable.Range(0, 11_000).Select(rank => "q" + rank + ": Int")) + " }";
        var edit = new ValueEdit("request.body.size", "\"M\"");

        Assert.Equal(conformance.Judge(Delivery("hello"), PriceAtMinimum, edit), conformance.Judge(Delivery(schema), PriceAtMinimum, edit));
    }

    [Fact]
    public void TheSchemaOfARootIsBuiltOnceForAContract()
    {
        var api = OpenApiContractReader.Parsed(new ContractDocument("api-pastry-2.0.yaml", Contract), Contract);
        var schemas = new ContractSchemas(api);
        var root = api.Paths!["/pastry/{name}"].Operations!.First().Value.RequestBody!.Content!["application/json"].Schema!;

        Assert.Same(schemas.Of(root), schemas.Of(root));
    }

    public static TheoryData<string> Probes() =>
    [
        "A", "C", "CB-default", "CB-example", "CB-x-cb", "CB-comp", "D", "DISC", "E", "EXV", "F", "G", "H", "I",
        "B-comp", "B-hdr", "B-links", "B-misc", "B-propnames", "B-tag", "B-uni.json",
    ];

    /// <summary>The probes of the contract reader's hostile tests through the conformance: no request reaches the server.</summary>
    [Theory]
    [MemberData(nameof(Probes))]
    public async Task NoHostileContractReachesTheServer(string probe)
    {
        var contract = Contracts.Text($"openapi/hostile/{(probe.Contains('.', StringComparison.Ordinal) ? probe : probe + ".yaml")}")
            .Replace("${server}", "http://127.0.0.1:" + ((IPEndPoint)server.LocalEndpoint).Port, StringComparison.Ordinal);

        conformance.Judge(Delivery(contract), PriceAtMinimum, new ValueEdit("request.body.size", "\"M\""));

        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Equal(0, Volatile.Read(ref connections));
    }

    public void Dispose() => server.Stop();

    private async Task Accept()
    {
        try
        {
            while (true)
            {
                using var client = await server.AcceptTcpClientAsync();
                Interlocked.Increment(ref connections);
            }
        }
        catch (Exception stopped) when (stopped is ObjectDisposedException or SocketException or InvalidOperationException)
        {
            // The server is stopped: nothing more to count.
        }
    }

    private static ConformanceFindings Expected(ConformanceReason? reason, string detail) =>
        reason is { } found ? new ConformanceFindings([new ConformanceFinding(found, detail)]) : ConformanceFindings.None();

    private static ReviewItemKey Key(string itemName) => new(new OperationKey("PATCH /pastry/{name}"), new ItemName(itemName));

    private static ProposedDelivery Delivery(string? contract) =>
        new(
            new ProposedContent(
                new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", Examples)]),
                new CoverageReport([])),
            contract is null ? null : new SourceContract("api-pastry-2.0.yaml", contract));
}
