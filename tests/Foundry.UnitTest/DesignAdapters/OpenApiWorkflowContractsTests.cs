using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>
/// What an Arazzo workflow reads of an OpenAPI contract (E3.2, E3.4), on the reference Order API 1.3 and on hostile
/// contracts.
/// </summary>
public sealed class OpenApiWorkflowContractsTests
{
    private readonly OpenApiWorkflowContracts contracts = new();

    [Fact]
    public async Task ReadsTheOperationsTheirSuccessTheirEnumerationsTheirLinksAndTheirNamedExamples()
    {
        var contract = await contracts.ReadAsync(Contracts.Document("reference/arazzo-order-flow/order-api-1.3.yaml"), TestContext.Current.CancellationToken);

        Assert.Equal(new WorkflowSource("order-api", "../order-api-1.3.yaml"), contract.Source);
        Assert.Equal(
            ["POST /orders", "GET /orders/{orderId}", "POST /orders/{orderId}/payments", "GET /payments/{paymentId}"],
            contract.Operations.Operations.Select(operation => operation.Key.Value));
        var create = Operation(contract, "POST /orders");
        Assert.Equal("createOrder", create.Facts.Address.Identifier);
        Assert.Equal(new SuccessStatus(201), create.Facts.Behaviour.Answer.Success);
        Assert.Equal([new EnumeratedField("status", ["CREATED", "PAID", "CANCELLED"])], create.Facts.Behaviour.Answer.Terms.Fields.Fields);
        Assert.Equal(
            [
                new ContractLink(new LinkTarget("payOrder", null), [new LinkParameter("orderId", "$response.body#/id")]),
                new ContractLink(new LinkTarget("getOrder", null), [new LinkParameter("orderId", "$response.body#/id")]),
            ],
            create.Facts.Behaviour.Answer.Terms.Links.Links);
        var read = Operation(contract, "GET /orders/{orderId}");
        Assert.Equal([new DeclaredParameter("orderId", ParameterPlace.Path)], read.Facts.Address.Parameters.Parameters);
        var readings = read.Facts.Behaviour.Examples.Examples;
        Assert.Equal(["commande-en-attente", "autre-commande", "commande-payee"], readings.Select(example => example.Name));
        Assert.Equal([KeyValuePair.Create("orderId", "ORD-999999")], readings[1].Scalars.Parameters);
        Assert.Equal([KeyValuePair.Create("/id", "ORD-999999"), KeyValuePair.Create("/status", "PAID")], readings[1].Scalars.Body);
    }

    [Fact]
    public async Task ALocalOperationRefNamesItsOperationAndAPathParameterOfThePathIsDeclared()
    {
        var contract = await contracts.ReadAsync(Contracts.Inline("""
            openapi: 3.0.3
            info: {title: "Shop / API !", version: "1.0"}
            paths:
              /carts:
                post:
                  responses:
                    "201":
                      description: created
                      links:
                        read:
                          operationRef: "#/paths/~1carts~1{cartId}/get"
                          parameters: {path.cartId: "$response.header.Location"}
              /carts/{cartId}:
                parameters:
                  - {name: cartId, in: path, required: true, schema: {type: string}}
                get:
                  responses:
                    default: {description: any}
            """), TestContext.Current.CancellationToken);

        Assert.Equal("shop-api", contract.Source.Name);
        Assert.Equal(
            [new ContractLink(new LinkTarget(null, new OperationKey("GET /carts/{cartId}")), [new LinkParameter("path.cartId", "$response.header.Location")])],
            Operation(contract, "POST /carts").Facts.Behaviour.Answer.Terms.Links.Links);
        var read = Operation(contract, "GET /carts/{cartId}");
        Assert.Null(read.Facts.Behaviour.Answer.Success);
        Assert.Equal([new DeclaredParameter("cartId", ParameterPlace.Path)], read.Facts.Address.Parameters.Parameters);
    }

    [Fact]
    public async Task ADocumentThatIsNoOpenApi3IsNotSupported()
    {
        await Assert.ThrowsAsync<ContractNotSupportedException>(async () => await contracts.ReadAsync(Contracts.Inline("asyncapi: 2.6.0\ninfo: {title: A, version: '1'}\n"), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ContractNotSupportedException>(async () => await contracts.ReadAsync(Contracts.Inline("[: not yaml"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AHostileContractIsReadWithinItsBounds()
    {
        var examples = string.Join("\n", Enumerable.Range(0, 60).Select(index => $"                e{index}:\n                  value: {{id: X{index}}}"));
        var paths = string.Join("\n", Enumerable.Range(0, 600).Select(index => $"  /p{index}:\n    get:\n      responses:\n        \"200\": {{description: ok}}"));
        var contract = await contracts.ReadAsync(Contracts.Inline($"""
            openapi: 3.0.3
            info: {"{"}title: Wide, version: "1.0"{"}"}
            paths:
              /items:
                get:
                  responses:
                    "200":
                      description: ok
                      content:
                        application/json:
                          examples:

            """ + examples + "\n" + paths + "\n"), TestContext.Current.CancellationToken);

        Assert.Equal(OpenApiWorkflowContracts.MostOperations, contract.Operations.Operations.Count);
        var read = Operation(contract, "GET /items").Facts.Behaviour.Examples.Examples;
        Assert.Equal(OpenApiWorkflowContracts.MostExamples, read.Count);
        Assert.Equal("e49", read[^1].Name);
    }

    [Fact]
    public async Task ADeepOrWideExampleKeepsItsFirstScalarsOnly()
    {
        var deep = string.Concat(Enumerable.Repeat("{a: ", 30)) + "1" + new string('}', 30);
        var wide = "{" + string.Join(", ", Enumerable.Range(0, 300).Select(index => $"f{index}: {index}")) + "}";
        var contract = await contracts.ReadAsync(Contracts.Inline($$"""
            openapi: 3.0.3
            info: {title: Wide, version: "1.0"}
            paths:
              /items:
                get:
                  responses:
                    "200":
                      description: ok
                      content:
                        application/json:
                          examples:
                            deep:
                              value: {{deep}}
                            wide:
                              value: {{wide}}
            """), TestContext.Current.CancellationToken);

        var read = Operation(contract, "GET /items").Facts.Behaviour.Examples.Examples;
        Assert.Empty(read[0].Scalars.Body);
        Assert.Equal(OpenApiWorkflowContracts.MostScalars, read[1].Scalars.Body.Count);
        Assert.Equal("0", read[1].Scalars.Body["/f0"]);
    }

    [Fact]
    public async Task AnIncompleteContractIsReadWithADefaultSourceAndWithoutFailing()
    {
        var contract = await contracts.ReadAsync(new ContractDocument("specs/!!!", """
            openapi: 3.0.3
            info: {version: "1.0"}
            paths:
              /orders:
                parameters:
                  - {name: page, in: query, schema: {type: integer}}
              /carts:
                get:
                  operationId: listCarts
            """), TestContext.Current.CancellationToken);

        Assert.Equal(new WorkflowSource("contract", "../contract.yaml"), contract.Source);
        var carts = Assert.Single(contract.Operations.Operations);
        Assert.Equal("GET /carts", carts.Key.Value);
        Assert.Null(carts.Facts.Behaviour.Answer.Success);
    }

    [Fact]
    public async Task TheFirstSuccessByStatusItsJsonBodyAndItsLinksAreRead()
    {
        var contract = await contracts.ReadAsync(Contracts.Inline("""
            openapi: 3.0.3
            info: {title: Shop, version: "1.0"}
            paths:
              /carts:
                post:
                  responses:
                    "201":
                      description: created
                      content:
                        application/json:
                          schema: {type: object, properties: {status: {type: string, enum: [CREATED]}}}
                    "200":
                      description: ok
                      content:
                        text/plain:
                          schema: {type: object, properties: {line: {type: string, enum: [PLAIN]}}}
                        application/json:
                          schema: {type: object, properties: {status: {type: string, enum: [READY, {step: }]}}}
                      links:
                        empty: {operationId: getCart, parameters: {cartId: null}}
                        constant: {operationId: getCart, parameters: {page: 42}}
                        notAPath: {operationRef: "#/components/links/get"}
                        noPath: {operationRef: "#/paths//get"}
                        escaped: {operationRef: "#/paths/~1a~0b/get"}
              /files:
                get:
                  responses:
                    "200":
                      description: ok
                      content:
                        application/xml:
                          schema: {type: object, properties: {kind: {type: string, enum: [XML]}}}
            """), TestContext.Current.CancellationToken);

        var answer = Operation(contract, "POST /carts").Facts.Behaviour.Answer;
        Assert.Equal(new SuccessStatus(200), answer.Success);
        Assert.Equal([new EnumeratedField("status", ["READY", "{\"step\":null}"])], answer.Terms.Fields.Fields);
        Assert.Equal(
            [
                new ContractLink(new LinkTarget("getCart", null), []),
                new ContractLink(new LinkTarget("getCart", null), [new LinkParameter("page", "42")]),
                new ContractLink(new LinkTarget(null, null), []),
                new ContractLink(new LinkTarget(null, null), []),
                new ContractLink(new LinkTarget(null, new OperationKey("GET /a~b")), []),
            ],
            answer.Terms.Links.Links);
        Assert.Equal([new EnumeratedField("kind", ["XML"])], Operation(contract, "GET /files").Facts.Behaviour.Answer.Terms.Fields.Fields);
    }

    [Fact]
    public async Task AnExampleIsReadByJsonPointerThroughItsArraysAndEscapedKeysToItsDepthBound()
    {
        var nested = (string open, int levels) => string.Concat(Enumerable.Repeat(open, levels)) + "1"
            + new string(open == "[" ? ']' : '}', levels);
        var contract = await contracts.ReadAsync(Contracts.Inline($$"""
            openapi: 3.0.3
            info: {title: Items, version: "1.0"}
            paths:
              /items:
                get:
                  responses:
                    "200":
                      description: ok
                      content:
                        application/json:
                          examples:
                            items:
                              value: {items: [{id: 1}, {id: 2}]}
                            escaped:
                              value: {"a/b": 1, "a~b": 2, none: null}
                            deepest:
                              value: {{nested("{a: ", OpenApiWorkflowContracts.Deepest)}}
                            deeper:
                              value: {{nested("{a: ", OpenApiWorkflowContracts.Deepest + 1)}}
                            arrays:
                              value: {{nested("[", 30)}}
            """), TestContext.Current.CancellationToken);

        var read = Operation(contract, "GET /items").Facts.Behaviour.Examples.Examples;
        Assert.Equal([KeyValuePair.Create("/items/0/id", "1"), KeyValuePair.Create("/items/1/id", "2")], read[0].Scalars.Body);
        Assert.Equal([KeyValuePair.Create("/a~1b", "1"), KeyValuePair.Create("/a~0b", "2"), KeyValuePair.Create("/none", "null")], read[1].Scalars.Body);
        Assert.Equal([KeyValuePair.Create(string.Concat(Enumerable.Repeat("/a", OpenApiWorkflowContracts.Deepest)), "1")], read[2].Scalars.Body);
        Assert.Empty(read[3].Scalars.Body);
        Assert.Empty(read[4].Scalars.Body);
    }

    [Fact]
    public async Task AContractIsRequired() => await Assert.ThrowsAsync<ArgumentNullException>("contract", async () => await contracts.ReadAsync(null!, TestContext.Current.CancellationToken));

    private static WorkflowOperation Operation(WorkflowContract contract, string key) =>
        contract.Operations.Operations.First(operation => operation.Key.Value == key);
}
