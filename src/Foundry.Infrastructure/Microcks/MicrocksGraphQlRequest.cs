using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Foundry.Infrastructure.OpenApi;
using Foundry.Toolkit.JsonTrees;
using GraphQLParser;
using GraphQLParser.AST;
using GraphQLParser.Exceptions;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The request of an example of a GraphQL API: its query, its variables as JSON, the operation it names, and its call when Microcks can read it. A
/// content that is no JSON with a query is given as it is, for a person to read: the mock refuses it.
/// </summary>
internal sealed record MicrocksGraphQlRequest(string Query, string? Variables, string? OperationName, MicrocksGraphQlCall? Call)
{
    private static readonly JsonWriterOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly JsonDocumentOptions Deep = new() { MaxDepth = ReadingLimits.Depth };

    internal static MicrocksGraphQlRequest Of(string content)
    {
        if (Json(content) is not { } json || json.Path("query") is not { IsTextual: true } query)
        {
            return new(content, null, null, null);
        }

        var named = json.Path("operationName").AsText(string.Empty) is { Length: > 0 } name ? name : null;
        return new(query.AsText(), VariablesOf(content), named, MicrocksGraphQlCall.Of(query.AsText(), named, json.Path("variables")));
    }

    /// <summary>This text as JSON; none when it is not.</summary>
    internal static JsonTree? Json(string text)
    {
        try
        {
            return JsonTree.Read(text);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>The variables on one line, each number as it is written; none when there is none.</summary>
    private static string? VariablesOf(string content)
    {
        try
        {
            using var json = JsonDocument.Parse(content, Deep);
            return json.RootElement.TryGetProperty("variables", out var variables) && variables.ValueKind != JsonValueKind.Null ? Written(variables) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Written(JsonElement variables)
    {
        var text = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(text, Compact))
        {
            variables.WriteTo(writer);
        }

        return Encoding.UTF8.GetString(text.WrittenSpan);
    }
}

/// <summary>The call a query writes, as the mock of Microcks reads it: the first operation, or the one named, and the first value it asks for.</summary>
internal sealed class MicrocksGraphQlCall
{
    private static readonly ParserOptions Options = new() { Ignore = IgnoreOptions.All, MaxDepth = ReadingLimits.Depth };

    private readonly string verb;
    private readonly List<ASTNode> asked;
    private readonly JsonTree variables;

    private MicrocksGraphQlCall(GraphQLOperationDefinition operation, JsonTree variables)
    {
        verb = operation.Operation.ToString().ToUpperInvariant();
        asked = operation.SelectionSet.Selections;
        this.variables = variables;
    }

    /// <summary>Whether it asks for one value: Microcks answers each of several apart, and gives all of them or none.</summary>
    internal bool IsAlone => asked is [GraphQLField];

    /// <summary>None for a text that is no query, that names an operation it does not write, or that is too large to be read.</summary>
    internal static MicrocksGraphQlCall? Of(string query, string? operation, JsonTree variables)
    {
        if (query.Length > ReadingLimits.Characters)
        {
            return null;
        }

        try
        {
            return Parser.Parse(query, Options).Definitions.OfType<GraphQLOperationDefinition>()
                .FirstOrDefault(written => operation is null || written.Name?.StringValue == operation) is { } found ? new(found, variables) : null;
        }
        catch (Exception unreadable) when (unreadable is GraphQLParserException or GraphQLSyntaxErrorException or GraphQLMaxDepthExceededException)
        {
            return null;
        }
    }

    /// <summary>Whether it may ask for this operation: one a fragment asks for is not looked for.</summary>
    internal bool Asks(string operationVerb, string name) =>
        verb == operationVerb && asked.Exists(value => value is not GraphQLField field || field.Name.StringValue == name);

    /// <summary>
    /// What the mock looks for (<c>?id=abc?lang=fr</c>): each argument the rules name (<c>id &amp;&amp; lang</c>) that is a text or a variable, in the order of
    /// their names. A variable that is not given, null or a list is an empty text there; a number or a value written in the query counts for nothing.
    /// </summary>
    internal string CriteriaOf(string rules)
    {
        var named = rules.Split("&&", StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
        return string.Concat(asked.OfType<GraphQLField>().Take(1)
            .SelectMany(field => field.Arguments?.Items ?? [])
            .Select(argument => (Name: argument.Name.StringValue, Value: ValueOf(argument.Value)))
            .Where(argument => argument.Value is not null && named.Contains(argument.Name))
            .OrderBy(argument => argument.Name, StringComparer.Ordinal)
            .Select(argument => "?" + argument.Name + "=" + argument.Value));
    }

    private string? ValueOf(GraphQLValue value) => value switch
    {
        GraphQLStringValue text => text.Value.ToString(),
        GraphQLVariable variable when !variables.IsMissing => variables.Path(variable.Name.StringValue).AsText(string.Empty),
        _ => null,
    };
}
