namespace Foundry.Application.Design.Published;

/// <summary>The mock of a method of a gRPC service: how Microcks chooses its answer, and its first examples in the order of Microcks.</summary>
public sealed record GrpcMethodMock(string Method, GrpcMockChoice Choice, IReadOnlyList<GrpcMockExample> Examples)
{
    /// <summary>The fields whose values it compares; none unless it is <see cref="GrpcMockChoice.Fields"/>.</summary>
    public IReadOnlyList<string> Compared { get; init; } = [];

    /// <summary>How many more examples Microcks holds, which are not given.</summary>
    public int LeftOut { get; init; }
}

/// <summary>How Microcks chooses the example that answers a message.</summary>
public enum GrpcMockChoice
{
    /// <summary>By the values of some fields (<c>QUERY_ARGS</c>), and by none when no example has them.</summary>
    Fields,

    /// <summary>The same example answers every message.</summary>
    Same,

    /// <summary>By another dispatcher, set by a person, or by fields of a contract that cannot be read.</summary>
    Untold,
}

/// <summary>An example Microcks holds: its name, its message and its response as JSON, as Microcks holds them, and what the mock answers to this very message.</summary>
public sealed record GrpcMockExample(string Name, string Request, string Response, GrpcMockAnswer Answer)
{
    /// <summary>The name of the gRPC status the mock gives with it (<c>NOT_FOUND</c>), its response being then the text of the error; none for a success.</summary>
    public string? Error { get; init; }

    /// <summary>The name of the example the mock answers with instead; none unless it is <see cref="GrpcMockAnswer.Another"/>.</summary>
    public string? Given { get; init; }
}

/// <summary>What the mock answers to the message of an example.</summary>
public enum GrpcMockAnswer
{
    /// <summary>The example.</summary>
    Itself,

    /// <summary>Another example.</summary>
    Another,

    /// <summary>An error of its own: the response it chooses does not follow the contract, or it received several messages, of which it takes one.</summary>
    Failed,

    /// <summary>Nothing: the message does not follow the contract, and no client sends it.</summary>
    Unsent,

    /// <summary>Microcks does not tell it.</summary>
    Untold,
}
