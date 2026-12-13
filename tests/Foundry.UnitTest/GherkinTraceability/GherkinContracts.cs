using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.GherkinTraceability;

/// <summary>
/// Builds the contract of gherkin-traceability.feature in business words: « Pastry Orders 1.0 », reading a pastry by its
/// name and ordering one whose size follows a pattern. No request field declares a value, so a scenario row's value is the
/// one the example takes (rank 2 of PRD §9).
/// </summary>
internal static class GherkinContracts
{
    internal static readonly OperationKey ReadPastry = new("GET /pastry/{name}");
    internal static readonly OperationKey OrderPastry = new("POST /orders");
    internal static readonly OperationKey RemovePastry = new("DELETE /pastry/{name}");
    internal static readonly ContractDocument Document = new("pastry-orders-1.0.yaml", "contrat Pastry Orders");

    private static readonly Dictionary<string, OperationKey> Operations = new()
    {
        ["lire une pâtisserie"] = ReadPastry,
        ["commander une pâtisserie"] = OrderPastry,
        ["retirer une pâtisserie"] = RemovePastry,
    };

    private static readonly MediaType Json = new("application/json");

    internal static OperationKey Operation(string businessName) =>
        Operations.TryGetValue(businessName, out var key)
            ? key
            : throw new ArgumentException("Opération inconnue des scénarios : " + businessName, nameof(businessName));

    internal static RestContract PastryOrders(string sizePattern) => PastryOrders(sizePattern, []);

    /// <summary>
    /// Pastry Orders 1.0 that also removes a pastry by its name, and answers that removal only with an error: a scenario
    /// linked to it gives no example.
    /// </summary>
    internal static RestContract PastryOrdersWithRemoval(string sizePattern, string errorStatus)
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["name"] = Text(SchemaConstraints.None()) };
        return PastryOrders(
            sizePattern,
            [
                new ContractOperation(
                    RemovePastry,
                    new OperationSpecification(new RequestSpecification(new ParameterSpecifications(parameters), null), Response(errorStatus, Text(SchemaConstraints.None())))),
            ]);
    }

    private static RestContract PastryOrders(string sizePattern, IReadOnlyList<ContractOperation> others)
    {
        var fields = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = Text(SchemaConstraints.None()),
            ["size"] = Text(new SchemaConstraints(NumericRange.None(), sizePattern)),
        };
        var pastry = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(fields, ["name", "size"]), null)));
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["name"] = Text(SchemaConstraints.None()) };
        return new RestContract(
            ApiIdentity.Of("Pastry Orders", "1.0"),
            new ContractPaths(
                new ContractOperations(
                [
                    new ContractOperation(
                        ReadPastry,
                        new OperationSpecification(new RequestSpecification(new ParameterSpecifications(parameters), null), Response("200", pastry))),
                    new ContractOperation(
                        OrderPastry,
                        new OperationSpecification(new RequestSpecification(ParameterSpecifications.None(), pastry), Response("201", pastry))),
                    .. others,
                ]),
                new UnresolvedReferences([])));
    }

    private static ResponseSpecifications Response(string status, SchemaSpecification body) =>
        new([ContentResponse.Of(status, new DeclaredContent(Json, new BodySpecification(body, DeclaredExamples.None())))]);

    private static SchemaSpecification Text(SchemaConstraints constraints) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()), constraints);
}
