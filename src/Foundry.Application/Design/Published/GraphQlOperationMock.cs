namespace Foundry.Application.Design.Published;

/// <summary>The mock of an operation of a GraphQL API, named by its verb then its name (<c>QUERY film</c>): how Microcks chooses its answer, and its first examples in the order of Microcks.</summary>
public sealed record GraphQlOperationMock(string Operation, GraphQlMockChoice Choice, IReadOnlyList<GraphQlMockExample> Examples)
{
    /// <summary>How many more examples Microcks holds, which are not read.</summary>
    public int LeftOut { get; init; }
}

/// <summary>How Microcks chooses the example that answers a call.</summary>
public enum GraphQlMockChoice
{
    /// <summary>By the arguments of the call (<c>QUERY_ARGS</c>).</summary>
    Arguments,

    /// <summary>It has no dispatcher: the first example answers.</summary>
    First,

    /// <summary>By another dispatcher, set by a person.</summary>
    Rule,
}

/// <summary>
/// An example Microcks holds: its name, the query and the variables of its call, as JSON and none without variable, its response as Microcks holds
/// it, whatever the call asks of it, and what the mock answers to this very call.
/// </summary>
public sealed record GraphQlMockExample(string Name, string Query, string Response, GraphQlMockAnswer Answer)
{
    public string? Variables { get; init; }

    /// <summary>The operation the call names among those its query writes; none unless it names one.</summary>
    public string? OperationName { get; init; }

    /// <summary>The name of the example the mock answers with instead; none unless it is <see cref="GraphQlMockAnswer.Another"/>.</summary>
    public string? Given { get; init; }
}

/// <summary>What the mock answers to the call of an example.</summary>
public enum GraphQlMockAnswer
{
    /// <summary>The example.</summary>
    Itself,

    /// <summary>Another example.</summary>
    Another,

    /// <summary>No example.</summary>
    Nothing,

    /// <summary>Microcks does not tell it.</summary>
    Untold,
}
