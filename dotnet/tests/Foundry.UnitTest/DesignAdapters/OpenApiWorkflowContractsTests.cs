using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>
/// What an Arazzo workflow reads of an OpenAPI contract (E3.2, E3.4), on the reference Order API 1.3 and on hostile
/// contracts: the cases of SwaggerWorkflowContractsTest.java.
/// </summary>
public sealed class OpenApiWorkflowContractsTests
{
    private readonly OpenApiWorkflowContracts contracts = new();

    [Fact]
    public void ReadsTheOperationsTheirSuccessTheirEnumerationsTheirLinksAndTheirNamedExamples()
    {
        var contract = contracts.Read(Contracts.Document("reference/arazzo-order-flow/order-api-1.3.yaml"));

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
    public void ALocalOperationRefNamesItsOperationAndAPathParameterOfThePathIsDeclared()
    {
        var contract = contracts.Read(Contracts.Inline("""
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
            """));

        Assert.Equal("shop-api", contract.Source.Name);
        Assert.Equal(
            [new ContractLink(new LinkTarget(null, new OperationKey("GET /carts/{cartId}")), [new LinkParameter("path.cartId", "$response.header.Location")])],
            Operation(contract, "POST /carts").Facts.Behaviour.Answer.Terms.Links.Links);
        var read = Operation(contract, "GET /carts/{cartId}");
        Assert.Null(read.Facts.Behaviour.Answer.Success);
        Assert.Equal([new DeclaredParameter("cartId", ParameterPlace.Path)], read.Facts.Address.Parameters.Parameters);
    }

    [Fact]
    public void ADocumentThatIsNoOpenApi3IsNotSupported()
    {
        Assert.Throws<ContractNotSupportedException>(() => contracts.Read(Contracts.Inline("asyncapi: 2.6.0\ninfo: {title: A, version: '1'}\n")));
        Assert.Throws<ContractNotSupportedException>(() => contracts.Read(Contracts.Inline("[: not yaml")));
    }

    [Fact]
    public void AHostileContractIsReadWithinItsBounds()
    {
        var examples = string.Join("\n", Enumerable.Range(0, 60).Select(index => $"                e{index}:\n                  value: {{id: X{index}}}"));
        var paths = string.Join("\n", Enumerable.Range(0, 600).Select(index => $"  /p{index}:\n    get:\n      responses:\n        \"200\": {{description: ok}}"));
        var contract = contracts.Read(Contracts.Inline($"""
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

            """ + examples + "\n" + paths + "\n"));

        Assert.Equal(OpenApiWorkflowContracts.MostOperations, contract.Operations.Operations.Count);
        var read = Operation(contract, "GET /items").Facts.Behaviour.Examples.Examples;
        Assert.Equal(OpenApiWorkflowContracts.MostExamples, read.Count);
        Assert.Equal("e49", read[^1].Name);
    }

    [Fact]
    public void ADeepOrWideExampleKeepsItsFirstScalarsOnly()
    {
        var deep = string.Concat(Enumerable.Repeat("{a: ", 30)) + "1" + new string('}', 30);
        var wide = "{" + string.Join(", ", Enumerable.Range(0, 300).Select(index => $"f{index}: {index}")) + "}";
        var contract = contracts.Read(Contracts.Inline($$"""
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
            """));

        var read = Operation(contract, "GET /items").Facts.Behaviour.Examples.Examples;
        Assert.Empty(read[0].Scalars.Body);
        Assert.Equal(OpenApiWorkflowContracts.MostScalars, read[1].Scalars.Body.Count);
        Assert.Equal("0", read[1].Scalars.Body["/f0"]);
    }

    private static WorkflowOperation Operation(WorkflowContract contract, string key) =>
        contract.Operations.Operations.First(operation => operation.Key.Value == key);
}
