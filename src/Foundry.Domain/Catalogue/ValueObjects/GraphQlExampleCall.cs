using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Foundry.Domain.Catalogue;

/// <summary>The call of an example of a GraphQL operation, and what the mock answers to it (FR-104, FR-105).</summary>
public sealed record GraphQlExampleCall(GraphQlRequest Request, GraphQlAnswered Answered)
{
    /// <summary>The call as a command to copy; none when the mock is known to answer it with something else than its example.</summary>
    public string? CurlTo(MockAddress mock) =>
        Answered is GraphQlAnswered.Itself or GraphQlAnswered.Untold ? GraphQlCall.CommandOf(mock, Request.Body()) : null;
}

/// <summary>What a call of a GraphQL API sends: its query, and what goes beside it.</summary>
public sealed record GraphQlRequest(string Query, GraphQlRequestInput Input)
{
    private static readonly JsonSerializerOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The body of the call, as JSON.</summary>
    public string Body() => "{\"query\":" + Written(Query) + Input.Beside(Written) + "}";

    private static string Written(string text) => JsonValue.Create(text).ToJsonString(Compact);
}

/// <summary>The variables of a call as JSON, none when it has none, and the name of the one to run among the operations its query writes, none unless it names one.</summary>
public sealed record GraphQlRequestInput(string? Variables, string? OperationName)
{
    internal string Beside(Func<string, string> written) =>
        (OperationName is null ? string.Empty : ",\"operationName\":" + written(OperationName)) + (Variables is null ? string.Empty : ",\"variables\":" + Variables);
}
