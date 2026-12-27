using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ResourceLifecycle;

/// <summary>
/// Order API 2.0 as the Background describes it, in the shape the contract reader of a generation answers: each operation
/// with its path parameters and its success response, whose body is an order, an <c>id</c> and a <c>status</c> the contract
/// enumerates. The swagger-parser reading of the reference Order API 2.0 is proven by the app tests.
/// </summary>
internal sealed partial class OrderLifecycleContract
{
    private static readonly SchemaSpecification Text = new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));

    private readonly OrderedDictionary<OperationKey, string> operations = [];
    private readonly Dictionary<OperationKey, ExampleValue> answers = [];
    private IReadOnlyList<string> statuses = [];
    private SchemaSpecification identifier = Text;

    public void Operation(string key, string status) => operations[new OperationKey(key)] = status;

    public void Statuses(IReadOnlyList<string> values) => statuses = [.. values];

    /// <summary>The schema of every path parameter.</summary>
    public void Identifier(SchemaSpecification schema) => identifier = schema;

    /// <summary>The example the contract gives the success response of the operation.</summary>
    public void Answer(string key, string json) => answers[new OperationKey(key)] = new ExampleValue(json);

    public RestContract Contract() =>
        new(
            ApiIdentity.Of("Order API", "2.0"),
            new ContractPaths(
                new ContractOperations([.. operations.Select(operation => Operation(operation.Key, operation.Value))])));

    [GeneratedRegex(@"\{([^}]+)}")]
    private static partial Regex PathParameter();

    private ContractOperation Operation(OperationKey key, string status)
    {
        OrderedDictionary<string, SchemaSpecification> parameters = [];
        foreach (Match match in PathParameter().Matches(key.Value))
        {
            parameters[match.Groups[1].Value] = identifier;
        }

        return new ContractOperation(
            key,
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(parameters), null),
                new ResponseSpecifications([ContentResponse.Of(status, new DeclaredContent(new MediaType("application/json"), new BodySpecification(Order(), Examples(key))))])));
    }

    private DeclaredExamples Examples(OperationKey key) =>
        answers.TryGetValue(key, out var answer) ? new DeclaredExamples(new Dictionary<string, ExampleValue> { ["example"] = answer }) : DeclaredExamples.None();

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
