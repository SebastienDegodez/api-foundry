using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The call of a GraphQL operation to copy (FR-103, FR-105): its query, one variable per argument, and an example of these variables. The
/// query holds names of the schema alone, never one of its texts.
/// </summary>
public sealed record GraphQlCall
{
    /// <summary>The values an example holds at most.</summary>
    private const int MostValues = 500;

    /// <summary>The lists and objects an example holds within one another at most: JSON is written on 64 levels, the body and its variables taking two.</summary>
    private const int MostLevels = 62;

    private static readonly JsonSerializerOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly JsonSerializerOptions Indented = new(Compact) { WriteIndented = true, NewLine = "\n" };

    private readonly JsonObject variables;

    private GraphQlCall(string query, JsonObject variables)
    {
        Query = query;
        this.variables = variables;
    }

    public string Query { get; }

    /// <summary>The example of its variables, as JSON.</summary>
    public string Variables() => variables.ToJsonString(Indented);

    /// <summary>The call of this operation; none when its arguments ask for more values, or deeper ones, than an example holds.</summary>
    public static GraphQlCall? Of(GraphQlTypes types, GraphQlOperation operation)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(operation);
        var allowance = new ExampleAllowance(MostValues, MostLevels);
        var sample = new GraphQlSample(types, allowance);
        var example = new JsonObject();
        foreach (var argument in operation.Field.Arguments().Take(MostValues + 1))
        {
            example[argument.Name()] = sample.Of(argument, GraphQlTrail.From(null));
        }

        return allowance.IsExceeded() ? null : new(QueryOf(types, operation), example);
    }

    /// <summary>The same call as a command, sent to the mock at this address; whatever the schema writes, it stays within one word of the shell.</summary>
    public string CurlTo(MockAddress mock)
    {
        var body = new JsonObject { ["query"] = Query, ["variables"] = variables.DeepClone() };
        return CommandOf(mock, body.ToJsonString(Compact));
    }

    /// <summary>The command that sends this body to the mock at this address, each text within one word of the shell.</summary>
    internal static string CommandOf(MockAddress mock, string body)
    {
        ArgumentNullException.ThrowIfNull(mock);
        return $"curl -X POST {ShellWord.Of(mock.Value)} \\\n  -H 'Content-Type: application/json' \\\n  --data-raw {ShellWord.Of(body)}";
    }

    private static string QueryOf(GraphQlTypes types, GraphQlOperation operation)
    {
        var (field, selection) = (operation.Field, new GraphQlSelection(types));
        var declared = Between(field.Arguments().Select(argument => $"${argument.Name()}: {argument.Type().Value}"));
        var passed = Between(field.Arguments().Select(argument => $"{argument.Name()}: ${argument.Name()}"));
        return $"{operation.Verb.ToLowerInvariant()} {field.Name()}{declared} {{\n  {field.Name()}{passed}{selection.Of(field)}\n}}{selection.FragmentsOf(field)}";
    }

    private static string Between(IEnumerable<string> arguments) => string.Join(", ", arguments) is { Length: > 0 } listed ? "(" + listed + ")" : string.Empty;
}
