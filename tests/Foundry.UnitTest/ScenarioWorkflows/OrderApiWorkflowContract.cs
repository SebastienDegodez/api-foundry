using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// Order API 1.3 as the Background of scenario-workflows.feature describes it, in the shape the workflow contracts gateway
/// answers: each operation with its operationId, its path parameters then its query ones, its success status, its named examples and their
/// scalar values, its links and the enumerated properties of its success body. The swagger-parser reading of the same
/// contract is proven by the infrastructure tests and the walking skeleton.
/// </summary>
internal sealed partial class OrderApiWorkflowContract
{
    private readonly OrderedDictionary<OperationKey, Draft> operations = [];

    public void Operation(string key, string identifier, int status, IReadOnlyList<string> examples, string links)
    {
        var draft = new Draft(new OperationKey(key), identifier, status);
        foreach (var example in examples)
        {
            draft.Examples[example] = new Scalars();
        }
        foreach (var link in links.Split(';').Select(text => text.Trim()).Where(link => link.Length > 0))
        {
            draft.Link(link);
        }
        operations[draft.Key] = draft;
    }

    /// <summary>One more named example of the operation, after those it already holds.</summary>
    public void Example(string identifier, string example) => DraftOf(identifier).Examples[example] = new Scalars();

    public void Parameter(string identifier, string example, string parameter, string value) =>
        DraftOf(identifier).Examples[example].Parameters[parameter] = value;

    public void Body(string identifier, string example, string pointer, string value) =>
        DraftOf(identifier).Examples[example].Body[pointer] = value;

    /// <summary>A query parameter the operation declares, after its path parameters.</summary>
    public void Query(string identifier, string parameter) => DraftOf(identifier).Queries.Add(parameter);

    public void Enumerate(string identifier, string field, IReadOnlyList<string> values) =>
        DraftOf(identifier).Fields.Add(new EnumeratedField(field, [.. values]));

    public WorkflowContract Contract() =>
        new(new WorkflowSource("order-api", "../order-api-1.3.yaml"), new WorkflowOperations([.. operations.Values.Select(draft => draft.Operation())]));

    private Draft DraftOf(string identifier) => operations.Values.First(draft => draft.Identifier == identifier);

    [GeneratedRegex(@"\{([^}]+)}")]
    private static partial Regex PathParameter();

    private sealed class Draft(OperationKey key, string identifier, int status)
    {
        internal OperationKey Key { get; } = key;

        internal string Identifier { get; } = identifier;

        internal OrderedDictionary<string, Scalars> Examples { get; } = [];

        internal List<ContractLink> Links { get; } = [];

        internal List<EnumeratedField> Fields { get; } = [];

        internal List<string> Queries { get; } = [];

        /// <summary><c>payOrder orderId=$response.body#/id</c>.</summary>
        internal void Link(string written)
        {
            var parts = written.Split(' ', 2);
            var parameter = parts[1].Trim().Split('=', 2);
            Links.Add(new ContractLink(new LinkTarget(parts[0], null), [new LinkParameter(parameter[0], parameter[1])]));
        }

        internal WorkflowOperation Operation()
        {
            var parameters = PathParameter().Matches(Key.Value).Select(match => new DeclaredParameter(match.Groups[1].Value, ParameterPlace.Path))
                .Concat(Queries.Select(query => new DeclaredParameter(query, ParameterPlace.Query)));
            return new WorkflowOperation(
                Key,
                new OperationFacts(
                    new OperationAddress(Identifier, new DeclaredParameters([.. parameters])),
                    new OperationBehaviour(
                        new OperationAnswer(new SuccessStatus(status), new AnswerTerms(new EnumeratedFields([.. Fields]), new ContractLinks([.. Links]))),
                        new NamedExamples([.. Examples.Select(example => new NamedExample(example.Key, new ExampleScalars(example.Value.Parameters, example.Value.Body)))]))));
        }
    }

    private sealed class Scalars
    {
        internal OrderedDictionary<string, string> Parameters { get; } = [];

        internal OrderedDictionary<string, string> Body { get; } = [];
    }
}
