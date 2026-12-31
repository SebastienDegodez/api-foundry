using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// The outline of the audit's reference contract (E1.9): the operations, responses, references and names the Gherkin
/// bindings of the audit give the rules, at the same lines; never a name or a reference inside an example.
/// </summary>
public sealed class YamlContractOutlinesTests
{
    private const string OrderApi = "reference/order-api-1.3-audit/order-api.yaml";
    private const string ClaimsApi = "reference/claims-api-0.9-security/claims-api.yaml";
    private const string Head = "openapi: 3.0.3\ninfo: {title: Bomb API, version: '1'}\n";

    private readonly YamlContractOutlines outlines = new();

    [Fact]
    public void ReadsTheApiItsOperationsAndTheirResponsesAtTheirLines()
    {
        var outline = outlines.Outline(Resources.Read(OrderApi));

        Assert.Equal(ApiIdentity.Of("Order API", "1.3"), outline.Api);
        Assert.Equal(
            ["POST /orders 8 [201 WithExample]", "GET /orders/{orderId} 35 [200 WithoutExample, 404 None]", "GET /shipments 53 [200 WithExample, 400 None]"],
            outline.Operations().Values.Select(Operation));
    }

    [Fact]
    public void ReadsEveryReferenceAtItsLineAndTheDeclaredPointers()
    {
        var outline = outlines.Outline(Resources.Read(OrderApi));

        Assert.Equal(
            [
                "#/components/schemas/Adress POST /orders 20",
                "#/components/schemas/Order POST /orders 27",
                "#/components/schemas/Order GET /orders/{orderId} 49",
                "#/components/schemas/Shipment GET /shipments 69",
            ],
            outline.References().Written.Select(reference => reference.Target + " " + Place(reference.Location)));
        Assert.Equal(["#/components/schemas/Adress"], outline.References().Unresolved().Select(reference => reference.Target));
        Assert.Equal("#/components/schemas/Address", outline.References().ClosestDeclared("#/components/schemas/Adress"));
    }

    [Fact]
    public void ReadsTheNamesOfParametersAndPropertiesButNeverOfAnExample()
    {
        var outline = outlines.Outline(Resources.Read(OrderApi));

        Assert.Equal(
            [
                "customerId POST /orders 17",
                "shippingAddress POST /orders 19",
                "orderId GET /orders/{orderId} 38",
                "order_id GET /shipments 56",
                "street #/components/schemas/Address 82",
                "city #/components/schemas/Address 84",
                "orderId #/components/schemas/Order 89",
                "customerId #/components/schemas/Order 91",
                "status #/components/schemas/Order 93",
                "carrier #/components/schemas/Shipment 98",
                "trackingCode #/components/schemas/Shipment 100",
            ],
            outline.Names().Values.Select(name => name.Spelling + " " + Place(name.Location)));
    }

    [Fact]
    public void ReadsAJsonContractIndentedWithTabs()
    {
        const string Json = "{\n\t\"openapi\": \"3.0.3\",\n\t\"info\": {\"title\": \"Tabbed API\", \"version\": \"1.0\"},\n"
            + "\t\"paths\": {\"/items\": {\"get\": {\"parameters\": [{\"name\": \"X-Trace\", \"in\": \"header\"}],"
            + " \"responses\": {\"4XX\": {\"description\": \"no\"}}}}}\n}\n";

        var outline = outlines.Outline(Json);

        Assert.Equal(["GET /items 4 [4XX None]"], outline.Operations().Values.Select(Operation));
        Assert.Empty(outline.Names().Values);
    }

    [Theory]
    [InlineData("swagger: '2.0'\ninfo: {title: Old API, version: '1'}\n")]
    [InlineData("openapi: 3.0.3\npaths: {}\n")]
    [InlineData("openapi: 3.0.3\ninfo: {title: Untitled}\n")]
    [InlineData("[a, b]\n")]
    [InlineData("openapi: [3\n")]
    [InlineData("")]
    public void RefusesWhatIsNotAnOpenApi3Document(string content)
    {
        Assert.Throws<ContractNotReadableException>(() => outlines.Outline(content));
    }

    [Fact]
    public void RefusesARecursiveAnchorInsteadOfWalkingItForever()
    {
        Assert.Equal(ContractNotReadableReason.Aliases, Reason(Recursive));
    }

    [Fact]
    public void RefusesAnAliasBombOfFiftyAliases()
    {
        Assert.Equal(ContractNotReadableReason.Aliases, Reason(Bomb(25, "{x: 1}")));
    }

    [Fact]
    public void RefusesAliasesThatExpandBeyondTheDocumentsText()
    {
        var wide = string.Concat(Enumerable.Range(0, 1000).Select(key => "k" + key + ": " + key + ", ")) + "z: 0}";

        Assert.Equal(ContractNotReadableReason.Aliases, Reason(Bomb(5, "{" + wide)));
    }

    [Fact]
    public void ReadsAContractThatSharesAResponseThroughAnAnchor()
    {
        const string Shared = Head + "paths:\n  /orders:\n    get:\n      responses:\n        '400': &problem\n"
            + "          description: Bad\n    post:\n      responses:\n        '400': *problem\n";

        Assert.Equal(["GET /orders 5 [400 None]", "POST /orders 9 [400 None]"], outlines.Outline(Shared).Operations().Values.Select(Operation));
    }

    [Fact]
    public void RefusesAnOperationWrittenTwiceInOnePath()
    {
        const string Twice = Head + "paths:\n  /orders:\n    post:\n      responses: {'201': {description: A}}\n"
            + "    post:\n      responses: {'400': {description: B}}\n";

        Assert.Equal(ContractNotReadableReason.DuplicateKey, Reason(Twice));
    }

    [Fact]
    public void ReadsWhatTheSecurityRulesNeedAndGivesOneFindingPerOwaspCategory()
    {
        var outline = outlines.Outline(Resources.Read(ClaimsApi));
        var security = Ruleset.Of(new RuleIdentity("claims-team", 1), RuleChoices.Of(["security"], new Dictionary<string, string>()));

        Assert.Equal(
            [
                "API1:2023 GET /claims/{claimId} 20",
                "API1:2023 DELETE /claims/{claimId} 29",
                "API2:2023 GET /claims/{claimId} 20",
                "API3:2023 POST /claims 43",
                "API4:2023 POST /claims 53",
                "API5:2023 DELETE /claims/{claimId} 29",
                "API6:2023 DELETE /claims/{claimId} 29",
                "API6:2023 POST /claims 36",
                "API7:2023 callbackUrl POST /claims 46",
                "API8:2023 #/servers/0 7",
                "API9:2023 #/servers/0 7",
                "API10:2023 HTTP://schemas.example.com/policy.yaml #/components/schemas/Claim 89",
            ],
            security.Audit(outline).Findings.Values
                .Where(finding => finding.Citation.Rule.Family == RuleFamily.Security)
                .Select(finding => string.Join(' ', finding.Observation.Arguments.Values) + " " + string.Join(", ", finding.Observation.Locations.Values.Select(Place))));
    }

    [Fact]
    public void ReadsWhatMakesAnErrorExpectedTheResourceInThePathTheConstrainedBodyAndTheSecurityThatApplies()
    {
        const string Expected = Head + "security:\n  - oauth2: [read:claims]\npaths:\n  /claims:\n"
            + "    get:\n      responses: {'200': {description: A}}\n"
            + "    delete:\n      security:\n        - oauth2: [write:claims]\n        - {}\n      responses: {'204': {description: A}}\n"
            + "    post:\n      security:\n        - bearer: []\n      requestBody:\n        $ref: '#/components/requestBodies/NewClaim'\n"
            + "      responses: {'201': {description: A}}\n"
            + "  /claims/{claimId}:\n"
            + "    put:\n      security: []\n      requestBody:\n        required: true\n        content:\n          application/json:\n"
            + "            schema:\n              $ref: '#/components/schemas/Node'\n      responses: {'200': {description: A}}\n"
            + "    patch:\n      security:\n        - {}\n        - oauth2: [write:claims]\n      requestBody:\n        content:\n"
            + "          application/json:\n            schema:\n              allOf:\n                - type: object\n"
            + "                  properties:\n                    tags:\n                      type: array\n"
            + "                      items: {type: string, format: uuid}\n      responses: {'200': {description: A}}\n"
            + "components:\n  requestBodies:\n    NewClaim:\n      content:\n        application/json:\n"
            + "          schema:\n            $ref: '#/components/schemas/Claim'\n"
            + "  schemas:\n    Claim:\n      type: object\n      required: [amount]\n      properties:\n        amount: {type: number}\n"
            + "    Node:\n      type: object\n      properties:\n        label: {type: string}\n        child:\n"
            + "          $ref: '#/components/schemas/Node'\n";

        Assert.Equal(
            [
                "GET /claims Authenticated, ScopedAuthorization",
                "DELETE /claims Unsecured, Public, ChangesState",
                "POST /claims ChangesState, ConstrainedBody, Authenticated",
                "PUT /claims/{claimId} Unsecured, Public, ChangesState, IdentifiedResource",
                "PATCH /claims/{claimId} Unsecured, Public, ChangesState, IdentifiedResource, ConstrainedBody",
            ],
            outlines.Outline(Expected).Operations().Values.Select(operation => operation.Location.Site.Name + " " + string.Join(", ", operation.Declaration.Traits.Values)));
    }

    [Theory]
    [InlineData("{type: object, required: [v]}", true)]
    [InlineData("{type: object, required: []}", false)]
    [InlineData("{type: string, format: date}", true)]
    [InlineData("{type: string, format: binary}", false)]
    [InlineData("{type: string, format: byte}", false)]
    [InlineData("{type: object, properties: {file: {type: string, format: binary}}}", false)]
    [InlineData("{type: object, required: [file], properties: {file: {type: string, format: binary}}}", true)]
    [InlineData("{type: string, pattern: '^C-'}", true)]
    [InlineData("{type: string, enum: [A]}", true)]
    [InlineData("{const: A}", true)]
    [InlineData("{type: number, multipleOf: 2}", true)]
    [InlineData("{type: number, minimum: 0}", true)]
    [InlineData("{type: number, maximum: 9}", true)]
    [InlineData("{type: number, exclusiveMinimum: 0}", true)]
    [InlineData("{type: number, exclusiveMaximum: 9}", true)]
    [InlineData("{type: string, minLength: 1}", true)]
    [InlineData("{type: string, maxLength: 9}", true)]
    [InlineData("{type: array, minItems: 1}", true)]
    [InlineData("{type: array, maxItems: 9}", true)]
    [InlineData("{type: object, minProperties: 1}", true)]
    [InlineData("{type: object, maxProperties: 9}", true)]
    [InlineData("{type: object, additionalProperties: {maxLength: 3}}", true)]
    [InlineData("{oneOf: [{type: string}, {type: integer, minimum: 1}]}", true)]
    [InlineData("{anyOf: [{type: string}, {pattern: x}]}", true)]
    [InlineData("{type: object, properties: {v: {type: string}}, additionalProperties: true}", false)]
    [InlineData("{$ref: '#/components/schemas/Missing'}", false)]
    [InlineData("{$ref: 'other.yaml#/components/schemas/Claim'}", false)]
    [InlineData("{$ref: '#/components/schemas/Bounded~1Claim'}", true)]
    public void ARequestBodyIsConstrainedByAnyOfTheKeywordsThatBoundWhatItAccepts(string schema, bool constrained)
    {
        var contract = Head + "paths:\n  /claims:\n    post:\n      requestBody:\n        content:\n          application/json:\n"
            + "            schema: " + schema + "\n      responses: {'201': {description: A}}\n"
            + "components:\n  schemas:\n    Bounded/Claim: {type: string, maxLength: 9}\n";

        Assert.Equal(constrained, outlines.Outline(contract).Operations().Values[0].Has(OperationTrait.ConstrainedBody));
    }

    /// <summary>A <c>default</c> response describes no particular status: it does not declare the expected error, a status or its range does.</summary>
    [Theory]
    [InlineData("default", "404")]
    [InlineData("'404'", "")]
    [InlineData("4XX", "")]
    public void ADefaultResponseDoesNotDeclareTheExpectedError(string status, string undeclared)
    {
        var contract = Head + "paths:\n  /claims/{claimId}:\n    get:\n      responses:\n        '200': {description: A}\n        "
            + status + ": {description: B}\n";

        Assert.Equal(undeclared, string.Join(", ", outlines.Outline(contract).Operations().Values[0].UndeclaredErrors()));
    }

    /// <summary>What a request takes through local references is an input, however it is reached; what no request reaches is not.</summary>
    [Theory]
    [InlineData("requestBody: {$ref: '#/components/requestBodies/Body'}", "Named")]
    [InlineData("parameters: [{$ref: '#/components/parameters/Filter'}]", "Filter")]
    [InlineData("requestBody: {content: {application/json: {schema: {type: array, maxItems: 9, items: {$ref: '#/components/schemas/a~1b'}}}}}", "a~1b")]
    [InlineData("requestBody: {content: {application/json: {schema: {$ref: '#/components/schemas/Holder/properties/part'}}}}", "Holder")]
    [InlineData("requestBody: {content: {application/json: {schema: {$ref: 'other.yaml#/components/schemas/Named'}}}}", "")]
    [InlineData("requestBody: {content: {application/json: {example: {$ref: '#/components/schemas/a~1b'}}}}", "")]
    [InlineData("responses: {'200': {description: A, content: {application/json: {schema: {$ref: '#/components/schemas/a~1b'}}}}}", "")]
    public void ASchemaIsAnInputWhenARequestReachesItThroughLocalReferences(string operation, string reached)
    {
        var contract = Head + "paths:\n  /claims:\n    post: {" + operation + "}\ncomponents:\n"
            + (operation.Contains("requestBodies", StringComparison.Ordinal)
                ? "  requestBodies:\n    Body: {content: {application/json: {schema: {$ref: '#/components/schemas/Named'}}}}\n" : string.Empty)
            + (operation.Contains("parameters/", StringComparison.Ordinal)
                ? "  parameters:\n    Filter: {name: filter, in: query, schema: {$ref: '#/components/schemas/Filter'}}\n" : string.Empty)
            + "  schemas:\n    Named: {type: string}\n    Filter: {type: string}\n    a/b: {type: string}\n"
            + "    Holder: {properties: {part: {type: string}, other: {type: string}}}\n    Unused: {type: string}\n";

        Assert.Equal(
            reached.Length == 0 ? [] : ["#/components/schemas/" + reached],
            outlines.Outline(contract).Marked(MarkKind.UnboundedSchema).Select(location => location.Site.Name));
    }

    /// <summary>A request never sends a readOnly property, nor what it holds; the same schema reached by another property is still an input (#969).</summary>
    [Theory]
    [InlineData("link: {type: string, readOnly: true}", "", "")]
    [InlineData("link: {type: string, readOnly: false}", "#/components/schemas/Order", "link")]
    [InlineData("audit: {readOnly: true, type: object, properties: {link: {type: string}}}", "", "")]
    [InlineData("audit: {readOnly: true, allOf: [{$ref: '#/components/schemas/Trace'}]}", "", "")]
    [InlineData("audit: {readOnly: true, allOf: [{$ref: '#/components/schemas/Trace'}]},\n      sent: {$ref: '#/components/schemas/Trace'}", "#/components/schemas/Trace", "sent, trace")]
    [InlineData("audit: {readOnly: true, type: object},\n      link: {type: string}", "#/components/schemas/Order", "link")]
    [InlineData("link: {type: string, readOnly: true}, note: {type: string}", "#/components/schemas/Order", "note")]
    [InlineData("link: {$ref: '#/components/schemas/Link'}, note: {type: integer}", "", "note")]
    [InlineData("link: {allOf: [{$ref: '#/components/schemas/Trace'}, {readOnly: true}]}", "", "")]
    [InlineData("link: {allOf: [{$ref: '#/components/schemas/Alias'}]}", "", "")]
    [InlineData("link: {$ref: '#/components/schemas/Loop'}", "", "link")]
    [InlineData("link: {type: array, maxItems: 2, items: {type: string, readOnly: true}}", "#/components/schemas/Order", "link")]
    public void WhatIsReadOnlyIsNotAnInput(string properties, string unbounded, string inputs)
    {
        var outline = outlines.Outline(Head + "paths:\n  /orders:\n    post:\n      requestBody: {content: {application/json: {schema: {$ref: '#/components/schemas/Order'}}}}\n"
            + "components:\n  schemas:\n    Trace: {properties: {trace: {type: string}}}\n    Link: {type: string, readOnly: true}\n    Alias: {$ref: '#/components/schemas/Link'}\n"
            + "    Loop: {allOf: [{$ref: '#/components/schemas/Loop'}]}\n    Order: {properties: {" + properties + "}}\n");

        Assert.Equal(unbounded, string.Join(", ", outline.Marked(MarkKind.UnboundedSchema).Select(location => location.Site.Name)));
        Assert.Equal(
            inputs.Split(", ", StringSplitOptions.RemoveEmptyEntries).Order(),
            outline.Names().Taken.Select(name => name.Spelling).Order());
    }

    /// <summary>A body that names a readOnly property, or something it holds, sends it; an inner readOnly property stays out.</summary>
    [Theory]
    [InlineData("audit", "Order, Trace", "link, trace")]
    [InlineData("audit/properties/sub", "Trace", "trace")]
    [InlineData("audit/properties/seen", "Order", "by")]
    public void ABodyThatNamesAReadOnlyPropertySendsIt(string named, string unbounded, string inputs)
    {
        var outline = outlines.Outline(Head + "paths:\n  /orders:\n    post:\n"
            + "      requestBody: {content: {application/json: {schema: {$ref: '#/components/schemas/Order/properties/" + named + "'}}}}\n"
            + "components:\n  schemas:\n    Trace: {properties: {trace: {type: string}}}\n    Order:\n      properties:\n        audit:\n"
            + "          readOnly: true\n          properties:\n            link: {type: string}\n"
            + "            seen: {readOnly: true, properties: {by: {type: string}}}\n            sub: {$ref: '#/components/schemas/Trace'}\n");

        Assert.Equal(unbounded.Split(", "), outline.Marked(MarkKind.UnboundedSchema).Select(location => location.Site.Name["#/components/schemas/".Length..]).Order());
        Assert.Equal(inputs, string.Join(", ", outline.Names().Taken.Select(name => name.Spelling).Where(name => name != "sub").Order()));
    }

    /// <summary>Only a property is readOnly: a request sends a parameter and its whole body whatever their schema says.</summary>
    [Theory]
    [InlineData("parameters: [{name: callbackUrl, in: query, schema: {type: string, readOnly: true}}]")]
    [InlineData("requestBody: {content: {application/json: {schema: {type: object, readOnly: true, properties: {callbackUrl: {type: string}}}}}}")]
    public void AReadOnlyParameterOrBodyIsStillAnInput(string request)
    {
        var outline = outlines.Outline(Head + "paths:\n  /orders:\n    post:\n      " + request + "\n");

        Assert.Single(outline.Marked(MarkKind.UnboundedSchema));
        Assert.Equal(["callbackUrl"], outline.Names().Taken.Select(name => name.Spelling));
    }

    /// <summary>A shared schema, a loop and a constraint read by an earlier operation give each operation its own answer.</summary>
    [Theory]
    [InlineData("Plain", false)]
    [InlineData("Loop", true)]
    [InlineData("Ring", true)]
    [InlineData("Late", true)]
    [InlineData("Alone", false)]
    public void EachOperationKnowsWhetherItsBodyIsConstrained(string schema, bool constrained)
    {
        const string Schemas = "components:\n  schemas:\n    Plain: {properties: {a: {type: string}}}\n"
            + "    Loop: {properties: {next: {$ref: '#/components/schemas/Ring'}, plain: {$ref: '#/components/schemas/Plain'}, end: {maxLength: 3}}}\n"
            + "    Ring: {properties: {next: {$ref: '#/components/schemas/Loop'}}}\n"
            + "    Late: {allOf: [{$ref: '#/components/schemas/Plain'}, {$ref: '#/components/schemas/Ring'}]}\n"
            + "    Alone: {items: {$ref: '#/components/schemas/Alone'}}\n";
        var paths = "Ring Plain Alone Late Loop".Split(' ').Select(name =>
            "  /" + name + ":\n    post:\n      requestBody: {content: {application/json: {schema: {$ref: '#/components/schemas/" + name + "'}}}}\n");

        var operation = outlines.Outline(Head + "paths:\n" + string.Concat(paths) + Schemas)
            .Operations().Values.Single(outlined => outlined.Location.Site.Name == "POST /" + schema);

        Assert.Equal(constrained, operation.Has(OperationTrait.ConstrainedBody));
    }

    [Fact]
    public void AKeyRepeatedInAnExamplePayloadIsNotAContractDefect()
    {
        Assert.Equal(ApiIdentity.Of("Claims API", "0.9"), outlines.Outline(Resources.Read(ClaimsApi)).Api);
    }

    [Fact]
    public void APropertyOrAPathNamedExamplesIsStillCheckedForKeysWrittenTwice()
    {
        const string Property = Head + "components:\n  schemas:\n    Box:\n      properties:\n        examples:\n"
            + "          type: string\n          type: integer\n";
        const string Path = Head + "paths:\n  /examples:\n    get: {}\n    get: {}\n";
        const string ParameterExample = Head + "paths:\n  /boxes:\n    get:\n      parameters:\n        - name: q\n"
            + "          in: query\n          examples:\n            two:\n              value: {a: 1, a: 2}\n"
            + "      responses: {'200': {description: A}}\n";

        Assert.Equal([ContractNotReadableReason.DuplicateKey, ContractNotReadableReason.DuplicateKey], [Reason(Property), Reason(Path)]);
        Assert.Equal(["GET /boxes"], outlines.Outline(ParameterExample).Operations().Values.Select(operation => operation.Location.Site.Name));
    }

    [Theory]
    [InlineData("swagger: '2.0'")]
    [InlineData("[a, b]")]
    public void NamesWhyADocumentIsNotReadable(string content)
    {
        Assert.Equal(ContractNotReadableReason.NotOpenApi, Reason(content));
    }

    [Fact]
    public void NamesAliasesDuplicateKeysAndSizeAsTheirOwnReasons()
    {
        const string Twice = Head + "paths:\n  /orders:\n    post: {}\n    post: {}\n";

        Assert.Equal(
            [ContractNotReadableReason.Aliases, ContractNotReadableReason.Aliases, ContractNotReadableReason.DuplicateKey, ContractNotReadableReason.TooLarge],
            [Reason(Bomb(25, "{x: 1}")), Reason(Recursive), Reason(Twice), Reason(Head + "x: '" + new string('a', 8 * 1024 * 1024) + "'\n")]);
    }

    /// <summary>Each node keeps its pointer: one key of 200,000 characters above 2,000 fields took several GiB (#968).</summary>
    [Theory]
    [InlineData("{type: string}")]
    [InlineData("{}")]
    public void RefusesAKeyTooLongForWhatItHoldsBeforeSpellingItAtEachNode(string field)
    {
        var fields = string.Join(", ", Enumerable.Range(0, 2000).Select(index => "f" + index + ": " + field));
        var hostile = Head + "components:\n  schemas:\n    ? " + new string('k', 200_000) + "\n    : {properties: {" + fields + "}}\n";
        var before = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(ContractNotReadableReason.LongKeys, Reason(hostile));
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 1_000_000_000);
    }

    [Fact]
    public void ReadsALongKeyThatHoldsFewNodes()
    {
        var key = new string('k', 200_000);

        Assert.Equal(
            ["#/components/schemas/" + key],
            outlines.Outline(Head + "components:\n  schemas:\n    ? " + key + "\n    : {additionalProperties: true}\n").Marked(MarkKind.OpenSchema).Select(location => location.Site.Name));
    }

    [Fact]
    public void RefusesAStreamOfSeveralDocumentsAsSnakeYamlDoes()
    {
        Assert.Equal(
            ContractNotReadableReason.NotOpenApi,
            Reason(Head + "paths: {}\n---\n" + Head + "paths: {}\n"));
    }

    private const string Recursive = Head + "components:\n  schemas:\n    A: &a\n      properties:\n        b: *a\n";

    /// <summary><c>levels</c> mappings, each holding the previous one twice: 2^levels copies of the leaf for 2 x levels aliases.</summary>
    private static string Bomb(int levels, string leaf) =>
        Head + "components:\n  schemas:\n    l0: &a0 " + leaf + "\n"
        + string.Concat(Enumerable.Range(1, levels).Select(level => "    l" + level + ": &a" + level + " {x: *a" + (level - 1) + ", y: *a" + (level - 1) + "}\n"));

    private ContractNotReadableReason Reason(string content) =>
        Assert.Throws<ContractNotReadableException>(() => outlines.Outline(content)).Reason;

    private static string Operation(OperationOutline operation) =>
        Place(operation.Location) + " [" + string.Join(", ", operation.Responses().Values.Select(response => response.Status + " " + response.Body)) + "]";

    private static string Place(Location location) => location.Site.Name + " " + location.Line.Number;
}
