using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCorrection;

namespace Foundry.UnitTest.ContractCorrection;

/// <summary>
/// Ports TrafficEditsTest.java: the minimal patch that brings a contract in line with its traffic (E2.10, E2.13): a value
/// at the end of an enumeration, a name out of a required list, a response, an operation; found down the schemas through
/// local references, every other line kept byte for byte, and the places it refuses.
/// </summary>
public sealed class TrafficEditsTests
{
    private const string Head = "openapi: 3.0.3\ninfo:\n  title: Order API\n  version: '1.3'\n";
    private const string Contract = Head + "paths:\n  /orders:\n    post:\n      requestBody:\n        content:\n          application/json:\n            schema:\n              $ref: '#/components/schemas/NewOrder'\n      responses:\n        \"201\":\n          description: Created\n          content:\n            application/json:\n              schema:\n                $ref: '#/components/schemas/Order'\n  /orders/{orderId}:\n    get:\n      responses:\n        \"200\":\n          description: An order\ncomponents:\n  schemas:\n    NewOrder:\n      type: object\n      required:\n        - customer\n      properties:\n        customer:\n          $ref: '#/components/schemas/Customer'\n    Customer:\n      type: object\n      required:\n        - id\n        - email\n      properties:\n        id:\n          type: string\n        email:\n          type: string\n    Order:\n      type: object\n      properties:\n        status:\n          type: string\n          enum:\n            - PENDING\n            - PAID # the last one\n";

    private readonly YamlContractEditor editor = new();

    [Fact]
    public void AddsTheValuesAtTheEndOfABlockEnumeration()
    {
        var edited = Edit(Contract, new EnumExtension(Field("201", "status"), ["\"SHIPPED\"", "\"ON HOLD\"", "\"yes\"", "3"]));

        Assert.Equal(
            Replace(Contract, "- PAID # the last one\n", "- PAID # the last one\n" + "            - SHIPPED\n            - \"ON HOLD\"\n            - \"yes\"\n            - 3\n"),
            edited.Revised);
        Assert.Empty(edited.Refused);
    }

    [Fact]
    public void AddsAValueInsideAFlowEnumerationOnOneLine()
    {
        var contract = Replace(Contract, "enum:\n            - PENDING\n            - PAID # the last one\n", "enum: [PENDING, PAID ]   # the states\n");

        Assert.Equal(
            Replace(contract, "[PENDING, PAID ]", "[PENDING, PAID, SHIPPED]"),
            Edit(contract, new EnumExtension(Field("201", "status"), ["\"SHIPPED\""])).Revised);
        var empty = Replace(contract, "[PENDING, PAID ]", "[]");
        Assert.Equal(
            Replace(contract, "[PENDING, PAID ]", "[SHIPPED]"),
            Edit(empty, new EnumExtension(Field("201", "status"), ["\"SHIPPED\""])).Revised);
    }

    [Fact]
    public void ReleasesARequiredNameFoundThroughTheReferences()
    {
        var edited = Edit(Contract, new RequiredRelease(Field("request", "customer", "email")));

        Assert.Equal(Replace(Contract, "        - id\n        - email\n", "        - id\n"), edited.Revised);
    }

    [Fact]
    public void ReleasesTheOnlyRequiredNameAsAnEmptyList()
    {
        var edited = Edit(Contract, new RequiredRelease(Field("request", "customer")));

        Assert.Equal(Replace(Contract, "      required:\n        - customer\n", "      required: []\n"), edited.Revised);
    }

    [Fact]
    public void ReleasesANameOfAFlowList()
    {
        var contract = Replace(Contract, "required:\n        - id\n        - email\n", "required: [id, email, phone]\n");

        Assert.Equal(
            Replace(contract, "[id, email, phone]", "[id, phone]"),
            Edit(contract, new RequiredRelease(Field("request", "customer", "email"))).Revised);
    }

    [Fact]
    public void DeclaresAStatusAfterTheLastResponse()
    {
        var edited = Edit(Contract, new StatusDeclaration(new OperationKey("POST /orders"), new AddedResponse("202", "Observed response")));

        Assert.Equal(
            Replace(
                Contract,
                "                $ref: '#/components/schemas/Order'\n",
                "                $ref: '#/components/schemas/Order'\n        \"202\":\n" + "          description: Observed response\n"),
            edited.Revised);
    }

    [Fact]
    public void AddsAnOperationWithItsPathItemOrUnderItsPath()
    {
        var history = new OperationAddition(new OperationKey("GET /orders/{orderId}/history"), new AddedOperation(["orderId"], new AddedResponse("200", "Observed response")));
        var delete = new OperationAddition(new OperationKey("DELETE /orders/{orderId}"), new AddedOperation(["orderId"], new AddedResponse("204", "Observed response")));

        var edited = Edit(Contract, history, delete);

        const string Operation = "      parameters:\n        - name: orderId\n          in: path\n          required: true\n          schema:\n            type: string\n      responses:\n";
        Assert.Equal(
            Replace(
                Contract,
                "          description: An order\n",
                "          description: An order\n" + "    delete:\n" + Operation
                + "        \"204\":\n          description: Observed response\n"
                + "  /orders/{orderId}/history:\n    get:\n" + Operation
                + "        \"200\":\n          description: Observed response\n"),
            edited.Revised);
        Assert.Empty(edited.Refused);
    }

    [Fact]
    public void AddsAnOperationWithoutPathParameter()
    {
        var health = new OperationAddition(new OperationKey("GET /health"), new AddedOperation([], new AddedResponse("200", "Observed response")));

        Assert.Equal(
            Replace(
                Contract,
                "          description: An order\n",
                "          description: An order\n" + "  /health:\n    get:\n      responses:\n        \"200\":\n          description: Observed response\n"),
            Edit(Contract, health).Revised);
    }

    // The enumeration, the response and the operations all end after the same line: the deepest change comes first, as
    // YAML nests it, whatever the order of the edits; two operations of one new path share one path item
    [Fact]
    public void NestsTheChangesThatEndAfterTheSameLine()
    {
        const string Inline = Head + "paths:\n  /orders:\n    post:\n      responses:\n        \"201\":\n          description: Created\n          content:\n            application/json:\n              schema:\n                type: object\n                properties:\n                  status:\n                    type: string\n                    enum:\n                      - PENDING\n                      - PAID\n";
        IContractEdit[] edits =
        [
            new OperationAddition(new OperationKey("GET /health"), new AddedOperation([], new AddedResponse("200", "Observed response"))),
            new StatusDeclaration(new OperationKey("POST /orders"), new AddedResponse("202", "Observed response")),
            new OperationAddition(new OperationKey("GET /orders"), new AddedOperation([], new AddedResponse("200", "Observed response"))),
            new EnumExtension(Field("201", "status"), ["\"SHIPPED\""]),
            new OperationAddition(new OperationKey("POST /health"), new AddedOperation([], new AddedResponse("201", "Observed response"))),
            new OperationAddition(new OperationKey("GET /health"), new AddedOperation([], new AddedResponse("200", "Observed response"))),
        ];

        var edited = editor.Edit(Inline, edits);

        Assert.Equal(Inline + "                      - SHIPPED\n        \"202\":\n          description: Observed response\n    get:\n      responses:\n        \"200\":\n          description: Observed response\n  /health:\n    get:\n      responses:\n        \"200\":\n          description: Observed response\n    post:\n      responses:\n        \"201\":\n          description: Observed response\n", edited.Revised);
        Assert.Equal([edits[^1]], edited.Refused);
    }

    // A response and a new operation after the last operation of the last path
    [Fact]
    public void DeclaresTheStatusOfTheLastOperationBeforeTheNewPathItem()
    {
        var edited = Edit(
            Contract,
            new OperationAddition(new OperationKey("GET /health"), new AddedOperation([], new AddedResponse("200", "Observed response"))),
            new StatusDeclaration(new OperationKey("GET /orders/{orderId}"), new AddedResponse("404", "Observed response")));

        Assert.Equal(
            Replace(
                Contract,
                "          description: An order\n",
                "          description: An order\n        \"404\":\n          description: Observed response\n"
                + "  /health:\n    get:\n      responses:\n        \"200\":\n          description: Observed response\n"),
            edited.Revised);
        Assert.Empty(edited.Refused);
    }

    [Fact]
    public void RefusesWhatIsAlreadyDeclaredOrNotFound()
    {
        IContractEdit[] edits =
        [
            new StatusDeclaration(new OperationKey("POST /orders"), new AddedResponse("201", "Observed response")),
            new OperationAddition(new OperationKey("GET /orders/{orderId}"), new AddedOperation(["orderId"], new AddedResponse("200", "Observed response"))),
            new OperationAddition(new OperationKey("GET orders"), new AddedOperation([], new AddedResponse("200", "Observed response"))),
            new OperationAddition(new OperationKey("GET"), new AddedOperation([], new AddedResponse("200", "Observed response"))),
            new StatusDeclaration(new OperationKey("PUT /orders"), new AddedResponse("202", "Observed response")),
            new StatusDeclaration(new OperationKey("PUT"), new AddedResponse("202", "Observed response")),
            new EnumExtension(Field("201", "total"), ["\"X\""]),
            new EnumExtension(Field("201", "status"), ["{\"a\":1}"]),
            new EnumExtension(Field("201", "status"), ["not json"]),
            new EnumExtension(Field("404", "status"), ["\"X\""]),
            new EnumExtension(new DepartedField(new OperationKey("POST /orders"), new FieldPlace("201", new FieldTrail("header", ["status"]))), ["\"X\""]),
            new RequiredRelease(Field("request", "customer", "phone")),
            new RequiredRelease(Field("request")),
            new RequiredRelease(Field("201", "status")),
        ];

        var edited = editor.Edit(Contract, edits);

        Assert.Equal(Contract, edited.Revised);
        Assert.Equal(edits, edited.Refused);
    }

    [Fact]
    public void RefusesAFlowListOnSeveralLinesAndAnEnumerationThroughAnAlias()
    {
        var several = Replace(Contract, "enum:\n            - PENDING\n            - PAID # the last one\n", "enum: [PENDING,\n              PAID]\n");
        Assert.Equal(
            [new EnumExtension(Field("201", "status"), ["\"SHIPPED\""])],
            Edit(several, new EnumExtension(Field("201", "status"), ["\"SHIPPED\""])).Refused);
        var quoted = Replace(Contract, "required:\n        - id\n        - email\n", "required: [id, \"email\"]\n");
        Assert.Equal(
            Replace(quoted, "[id, \"email\"]", "[id]"),
            Edit(quoted, new RequiredRelease(Field("request", "customer", "email"))).Revised);
        var aliased = Replace(
            Replace(Contract, "enum:\n            - PENDING\n            - PAID # the last one\n", "enum: *states\n"),
            "          type: string\n        email:\n",
            "          type: string\n          enum: &states\n            - PENDING\n        email:\n");
        Assert.Single(Edit(aliased, new EnumExtension(Field("201", "status"), ["\"X\""])).Refused);
    }

    [Fact]
    public void FollowsAtMostSixteenReferences()
    {
        var chain = string.Concat(Enumerable.Range(0, 17).Select(index => "    Hop" + index + ":\n      $ref: '#/components/schemas/Hop" + (index + 1) + "'\n"))
            + "    Hop17:\n      $ref: '#/components/schemas/Order'\n";
        var far = Replace(
            Replace(Contract, "$ref: '#/components/schemas/Order'", "$ref: '#/components/schemas/Hop0'"),
            "  schemas:\n",
            "  schemas:\n" + chain);
        var near = Replace(
            Replace(Contract, "$ref: '#/components/schemas/Order'", "$ref: '#/components/schemas/Hop2'"),
            "  schemas:\n",
            "  schemas:\n" + Replace(Replace(chain, "Hop17'", "Hop3'"), "Hop3:\n      $ref: " + "'#/components/schemas/Hop4'", "Hop3:\n      $ref: '#/components/schemas/Order'"));

        Assert.Single(Edit(far, new EnumExtension(Field("201", "status"), ["\"S\""])).Refused);
        Assert.Empty(Edit(near, new EnumExtension(Field("201", "status"), ["\"S\""])).Refused);
        Assert.Single(Edit(Replace(Contract, "'#/components/schemas/Order'", "'other.yaml#/Order'"), new EnumExtension(Field("201", "status"), ["\"S\""])).Refused);
    }

    [Fact]
    public void WritesAValueAsYamlReadsIt()
    {
        Assert.Equal("SHIPPED", TrafficEdits.Yaml("\"SHIPPED\""));
        Assert.Equal("\"null\"", TrafficEdits.Yaml("\"null\""));
        Assert.Equal("\"12\"", TrafficEdits.Yaml("\"12\""));
        Assert.Equal("\"a: b\"", TrafficEdits.Yaml("\"a: b\""));
        Assert.Equal("true", TrafficEdits.Yaml("true"));
        Assert.Equal("1.5", TrafficEdits.Yaml("1.5"));
        Assert.Null(TrafficEdits.Yaml("[1]"));
        Assert.Null(TrafficEdits.Yaml(string.Empty));
    }

    private static string Replace(string text, string old, string replacement) => text.Replace(old, replacement, StringComparison.Ordinal);

    private EditedContract Edit(string contract, params IContractEdit[] edits) => editor.Edit(contract, edits);

    private static DepartedField Field(string part, params string[] names) =>
        new(new OperationKey("POST /orders"), new FieldPlace(part, new FieldTrail("body", [.. names])));
}
