using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ResourceLifecycle;

/// <summary>
/// Order API 2.0 as the Background describes it, in the shape the contract reader of a generation answers: each operation
/// with its path parameters and its success response, whose body is an order, an <c>id</c> and a <c>status</c> the contract
/// enumerates. The swagger-parser reading of the reference Order API 2.0 is proven by the app tests. Port of
/// OrderLifecycleContract.java.
/// </summary>
internal sealed partial class OrderLifecycleContract
{
    private static readonly SchemaSpecification Text = new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));

    private readonly OrderedDictionary<OperationKey, string> operations = [];
    private IReadOnlyList<string> statuses = [];

    public void Operation(string key, string status) => operations[new OperationKey(key)] = status;

    public void Statuses(IReadOnlyList<string> values) => statuses = [.. values];

    public RestContract Contract() =>
        new(
            ApiIdentity.Of("Order API", "2.0"),
            new ContractPaths(
                new ContractOperations([.. operations.Select(operation => Operation(operation.Key, operation.Value))]),
                new UnresolvedReferences([])));

    [GeneratedRegex(@"\{([^}]+)}")]
    private static partial Regex PathParameter();

    private ContractOperation Operation(OperationKey key, string status)
    {
        OrderedDictionary<string, SchemaSpecification> parameters = [];
        foreach (Match match in PathParameter().Matches(key.Value))
        {
            parameters[match.Groups[1].Value] = Text;
        }

        return new ContractOperation(
            key,
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(parameters), null),
                new ResponseSpecifications([new ResponseSpecification(status, new DeclaredContent(new MediaType("application/json"), new BodySpecification(Order(), DeclaredExamples.None())))])));
    }

    private SchemaSpecification Order()
    {
        OrderedDictionary<string, SchemaSpecification> properties = [];
        properties["id"] = Text;
        properties["status"] = new SchemaSpecification(
            new DeclaredValues(null, new EnumeratedValues(statuses.Select(value => new ExampleValue("\"" + value + "\"")))),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));
        return new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, ["id", "status"]), null)));
    }
}
