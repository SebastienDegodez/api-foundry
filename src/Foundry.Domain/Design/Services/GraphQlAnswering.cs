using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// What the mock of Microcks makes of the example of a GraphQL operation (E1.11): it evaluates each expression of its answer, and
/// tells the examples of an operation apart by the text of their arguments.
/// </summary>
public static class GraphQlAnswering
{
    private const string Template = "{{";

    /// <summary>Whether Microcks would evaluate an answer, as JSON text, instead of giving it.</summary>
    public static bool IsEvaluated(string json) => json.Contains(Template, StringComparison.Ordinal);

    /// <summary>The variables of a call, a JSON object, as the mock compares them: whatever their order, <c>1.10</c> as <c>1.1</c>; the same text for the same call.</summary>
    public static string Compared(string? variables) => string.Join('\n', (variables is null ? null : JsonText.Members(new ExampleValue(variables)) ?? [])
        ?.OrderBy(variable => variable.Key, StringComparer.Ordinal).Select(variable => variable.Key + "=" + Compared(variable.Value)) ?? []);

    private static string Compared(ExampleValue value) => value.Number()?.ToString("G29", CultureInfo.InvariantCulture) ?? value.Json;
}
