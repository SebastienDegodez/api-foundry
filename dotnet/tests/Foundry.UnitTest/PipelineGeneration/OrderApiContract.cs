using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PipelineGeneration;

/// <summary>
/// The Order API 1.0 of Karim's pipeline: six operations, of which four declare an error response (POST /orders a 409, the
/// three operations on one order a 404) and two none (GET /orders, POST /orders/{id}/cancel). The same contract is the
/// reference dataset <c>order-api-1.0</c> of the CLI, read there by the real OpenAPI reader. Port of OrderApiContract.java,
/// for the bindings of pipeline-generation.feature (EP-011-S11 proposal half).
/// </summary>
internal static class OrderApiContract
{
    public const string Name = "Order API 1.0";

    private static readonly MediaType Json = new("application/json");

    public static ContractDocument Document() => new("openapi.yaml", "contrat " + Name);

    public static RestContract RestContract() =>
        new(
            ApiIdentity.Of("Order API", "1.0"),
            new ContractPaths(
                new ContractOperations(
                [
                    Operation("GET /orders", "200"),
                    Operation("POST /orders", "201", "409"),
                    Operation("GET /orders/{id}", "200", "404"),
                    Operation("PUT /orders/{id}", "200", "404"),
                    Operation("DELETE /orders/{id}", "204", "404"),
                    Operation("POST /orders/{id}/cancel", "200"),
                ]),
                new UnresolvedReferences([])));

    private static ContractOperation Operation(string key, string success, params string[] errors)
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>();
        if (key.Contains("{id}", StringComparison.Ordinal))
        {
            parameters["id"] = new SchemaSpecification(
                new DeclaredValues(new ExampleValue("\"O-2001\""), EnumeratedValues.None()),
                new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));
        }

        var responses = new List<ResponseSpecification> { new(success, success == "204" ? null : Body()) };
        responses.AddRange(errors.Select(error => new ResponseSpecification(error, (DeclaredContent?)null)));
        return new ContractOperation(
            new OperationKey(key),
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(parameters), (SchemaSpecification?)null),
                new ResponseSpecifications(responses)));
    }

    private static DeclaredExamples Examples() =>
        new(new Dictionary<string, ExampleValue> { ["order"] = new ExampleValue("{\"id\":\"O-2001\",\"status\":\"PLACED\"}") });

    private static DeclaredContent Body() =>
        new(
            Json,
            new BodySpecification(
                new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None())),
                Examples()));
}
