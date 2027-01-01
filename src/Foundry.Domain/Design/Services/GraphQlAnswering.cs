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

    /// <summary>Whether a text is exactly an expression Foundry writes for a value that changes at every call (E2.14): what the mock makes of it is meant.</summary>
    public static bool IsWritten(string text) => DynamicForm.Writes(text);

    /// <summary>The variables of a call, a JSON object, as the mock compares them: whatever their order, <c>1.10</c> as <c>1.1</c>; the same text for the same call.</summary>
    public static string Compared(string? variables) => string.Join('\n', (variables is null ? null : JsonText.Members(new ExampleValue(variables)) ?? [])
        ?.OrderBy(variable => variable.Key, StringComparer.Ordinal).Select(variable => variable.Key + "=" + Compared(variable.Value)) ?? []);

    /// <summary>
    /// The fields a query asks of that operation and its answer, well-formed JSON, does not give, or that it asks with arguments, by their names (<c>policy.holder</c>), the ranks of the
    /// lists left aside; none known for a query the schema does not allow, or an answer it does not fit.
    /// </summary>
    public static IEnumerable<string>? Lacking(AskedGraphQl asked, AnswerTypes types, string operation, ExampleValue answer) =>
        types.IsObject(asked.Root) && types.OfField(asked.Root, operation) is { } type
        && asked.Selection.Of(asked.Root, types).FirstOrDefault(field => field.Name() == operation) is { } called
        && called.Fits(type, types) && !AnswerReader.IsTooLarge(called.Within, answer)
            ? new AnswerReader(types).Read(type, called.Within, answer)?.Places.Where(place => place.Kind is AnswerPlaceKind.Missing or AnswerPlaceKind.WithArguments).Select(place => place.Path.Text())
            : null;

    private static string Compared(ExampleValue value) => value.Number()?.ToString("G29", CultureInfo.InvariantCulture) ?? value.Json;
}
