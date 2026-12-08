using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ArazzoExamples;

/// <summary>
/// Order API 1.3 as the Background describes it, in the shape the contract reader of a generation answers: each operation
/// with its path parameters, then the query parameters a scenario adds, and its success response, an order (<c>id</c> and a <c>status</c> the contract enumerates) or a
/// payment (<c>id</c>, its schema example <c>PAY-5531</c>). The swagger-parser reading of the reference Order API 1.3 is
/// proven by the app tests.
/// </summary>
internal sealed partial class OrderApiRestContract
{
    private static readonly SchemaSpecification Text = new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));

    private readonly OrderedDictionary<OperationKey, string> operations = [];
    private readonly Dictionary<OperationKey, List<string>> queries = [];
    private IReadOnlyList<string> statuses = [];

    public void Operation(string key, string status) => operations[new OperationKey(key)] = status;

    public void Statuses(IReadOnlyList<string> values) => statuses = [.. values];

    /// <summary>A query parameter of the operation, a text, after its path parameters.</summary>
    public void Query(string key, string parameter)
    {
        var operation = new OperationKey(key);
        if (!queries.TryGetValue(operation, out var names))
        {
            queries[operation] = names = [];
        }
        names.Add(parameter);
    }

    public RestContract Contract() =>
        new(
            ApiIdentity.Of("Order API", "1.3"),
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
        foreach (var query in queries.GetValueOrDefault(key) ?? [])
        {
            parameters[query] = Text;
        }
        var body = key.Value.Contains("payment", StringComparison.Ordinal) ? Payment() : Order();
        return new ContractOperation(
            key,
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(parameters), null),
                new ResponseSpecifications([new ResponseSpecification(status, new DeclaredContent(new MediaType("application/json"), new BodySpecification(body, DeclaredExamples.None())))])));
    }

    private SchemaSpecification Order()
    {
        OrderedDictionary<string, SchemaSpecification> properties = [];
        properties["id"] = Text;
        properties["status"] = new SchemaSpecification(
            new DeclaredValues(null, new EnumeratedValues(statuses.Select(value => new ExampleValue("\"" + value + "\"")))),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));
        return Object(properties, ["id", "status"]);
    }

    /// <summary>A payment, its <c>id</c> declaring the example <c>PAY-5531</c>.</summary>
    private static SchemaSpecification Payment()
    {
        OrderedDictionary<string, SchemaSpecification> properties = [];
        properties["id"] = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("\"PAY-5531\""), EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));
        return Object(properties, ["id"]);
    }

    private static SchemaSpecification Object(OrderedDictionary<string, SchemaSpecification> properties, IReadOnlyList<string> required) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, required), null)));
}
