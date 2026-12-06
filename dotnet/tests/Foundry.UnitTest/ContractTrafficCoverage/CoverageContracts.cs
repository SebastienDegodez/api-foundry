using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractTrafficCoverage;

/// <summary>
/// Builds the REST contracts the coverage scenarios name: each operation with the parameters it declares, each a
/// <c>string</c>, and one response without body; nothing else of the contract decides the coverage. The OpenAPI reader is
/// proven by the infrastructure tests.
/// </summary>
internal static class CoverageContracts
{
    private static readonly SchemaSpecification Text = new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));

    /// <summary>The contract of that API, its operations each with its parameter names.</summary>
    public static RestContract Contract(ApiIdentity api, IEnumerable<KeyValuePair<string, string[]>> operations) =>
        new(api, new ContractPaths(
            new ContractOperations([.. operations.Select(operation => new ContractOperation(
                new OperationKey(operation.Key),
                new OperationSpecification(
                    new RequestSpecification(Parameters(operation.Value), (SchemaSpecification?)null),
                    new ResponseSpecifications([new ResponseSpecification("200", (DeclaredContent?)null)]))))]),
            new UnresolvedReferences([])));

    private static ParameterSpecifications Parameters(IEnumerable<string> names)
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>();
        foreach (var name in names)
        {
            parameters[name] = Text;
        }
        return new ParameterSpecifications(parameters);
    }
}
