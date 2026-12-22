using System.Text.Json;
using Foundry.Application.Catalogue;

namespace Foundry.Cli;

/// <summary>
/// The answer of a mock on one line (FR-501, FR-502): its status, its fields and the target it came from,
/// <c>201 refundId rf_7Hk2Qa · status ACCEPTED (mock)</c>. A member of an object is named by its path (<c>owner.name</c>), a
/// list is told by its count (<c>items [3]</c>); a body that is not JSON, or names a member by
/// half a surrogate pair, is shown as it is. Everything the answer holds is
/// untrusted: <see cref="TerminalText"/>.
/// </summary>
internal static class MockAnswerLine
{
    private const string Between = " · ";
    private const string Target = "(mock)";

    public static string Of(MockAnswerViewModel answer) =>
        string.Join(' ', ((string[])[answer.Status.ToString(System.Globalization.CultureInfo.InvariantCulture), Fields(answer.Body), Target]).Where(part => part.Length > 0));

    private static string Fields(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return string.Join(Between, Fields(string.Empty, document.RootElement));
        }
        catch (Exception unread) when (unread is JsonException or InvalidOperationException)
        {
            return TerminalText.Of(body.Trim());
        }
    }

    private static IEnumerable<string> Fields(string path, JsonElement element) =>
        element.ValueKind == JsonValueKind.Object && element.EnumerateObject().Any()
            ? element.EnumerateObject().SelectMany(member => Fields(path.Length == 0 ? member.Name : path + "." + member.Name, member.Value))
            : [((path.Length == 0 ? string.Empty : TerminalText.Of(path) + " ") + TerminalText.Of(Value(element)))];

    private static string Value(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => Text(element),
        JsonValueKind.Array => "[" + element.GetArrayLength() + "]",
        _ => element.GetRawText(),
    };

    /// <summary>The text of a string; as it is written when it holds half a surrogate pair, which is no text.</summary>
    private static string Text(JsonElement element)
    {
        try
        {
            return element.GetString()!;
        }
        catch (InvalidOperationException)
        {
            return element.GetRawText();
        }
    }
}
