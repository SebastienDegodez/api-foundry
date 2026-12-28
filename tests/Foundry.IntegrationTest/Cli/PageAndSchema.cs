using System.Text.Json;
using System.Text.RegularExpressions;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// Holds the document of <c>foundry call --schema</c> against the page of the operation and against its Markdown (NFR-P05): what one says
/// of a field, of a rule or of a response and the other does not. It reads the JSON of both, and no type of the code it checks.
/// </summary>
internal static partial class PageAndSchema
{
    private static readonly string[] Bounds = ["minimum", "maximum"];

    /// <summary>What the page and the document do not both say, each fact by where it is said; empty when they say the same.</summary>
    public static IReadOnlyList<string> Differences(JsonElement page, JsonElement document)
    {
        var operation = page.GetProperty("operation");
        List<string> shown = [
            "version " + page.GetProperty("version"), "key " + operation.GetProperty("key"), "description " + operation.GetProperty("description"),
            .. operation.GetProperty("fields").EnumerateArray().SelectMany(field => FactsOfPage("inputs", field)),
            .. operation.GetProperty("answers").EnumerateArray().SelectMany(ResponseOfPage)];
        List<string> told = [
            "version " + document.GetProperty("version"), "key " + document.GetProperty("key"), "description " + document.GetProperty("description"),
            .. document.GetProperty("inputs").EnumerateArray().SelectMany(field => Facts("inputs", field)),
            .. Responses(document).SelectMany(ResponseOfDocument)];
        return [.. shown.Except(told).Select(fact => "page only: " + fact), .. told.Except(shown).Select(fact => "command only: " + fact)];
    }

    /// <summary>The names, the values, the bounds and the statuses of the document the Markdown does not hold in the block of their field or response.</summary>
    public static IReadOnlyList<string> Missing(string markdown, JsonElement document)
    {
        List<string> blocks = [.. Block().Matches(markdown).Select(block => block.Groups["text"].Value)];
        var inputs = document.GetProperty("inputs").EnumerateArray().Where(field => !blocks.Any(block => Holds(block, field))).Select(field => "input " + field.GetProperty("name"));
        var responses = Responses(document).Where(response => !blocks.Any(block => HoldsResponse(block, response))).Select(response => "response " + response.GetProperty("status"));
        return [.. inputs, .. responses];
    }

    [GeneratedRegex(@"^```text\n(?<text>.*?)\n```$", RegexOptions.Singleline | RegexOptions.Multiline | RegexOptions.ExplicitCapture)]
    private static partial Regex Block();

    private static IEnumerable<JsonElement> Responses(JsonElement document) =>
        document.GetProperty("outputs").EnumerateArray().Concat(document.GetProperty("errors").EnumerateArray());

    private static bool HoldsResponse(string block, JsonElement response) =>
        block.Split('\n')[0].EndsWith(" " + response.GetProperty("status").GetString(), StringComparison.Ordinal)
        && response.GetProperty("fields").EnumerateArray().All(field => block.Split('\n').Any(line => Holds(line, field)));

    /// <summary>Whether this text names the field first, or after its label, and holds its values and its bounds, their thousands grouped.</summary>
    private static bool Holds(string text, JsonElement field) =>
        Regex.IsMatch(text.Split('\n')[0], @"(^|\W)" + Regex.Escape(field.GetProperty("name").GetString()!) + @"(\W|$)")
        && (!field.TryGetProperty("values", out var values) || Lists(text, values))
        && Bounds.All(bound => !field.TryGetProperty(bound, out var given) || text.Replace(",", string.Empty, StringComparison.Ordinal).Contains(" " + given.GetProperty("value").GetString(), StringComparison.Ordinal));

    /// <summary>Whether the text lists these values and no other after them.</summary>
    private static bool Lists(string text, JsonElement values) =>
        Regex.IsMatch(text, Regex.Escape(string.Join(", ", values.EnumerateArray().Select(value => value.GetString()))) + @"(?!\w|, \w)");

    private static IEnumerable<string> ResponseOfPage(JsonElement answer)
    {
        var at = "response " + answer.GetProperty("status");
        string[] content = answer.GetProperty("readable").GetBoolean() ? [at + " content " + (answer.GetProperty("type").ValueKind != JsonValueKind.Null)] : [];
        return [at + " readable " + answer.GetProperty("readable"), .. content, .. Said(at, answer, "description"), .. TypeOf(at, answer.GetProperty("type")), .. answer.GetProperty("fields").EnumerateArray().SelectMany(field => FactsOfPage(at, field, placed: false))];
    }

    private static IEnumerable<string> ResponseOfDocument(JsonElement response)
    {
        var at = "response " + response.GetProperty("status");
        return [.. response.EnumerateObject().Where(member => member.Name is not ("status" or "fields")).Select(member => $"{at} {member.Name} {member.Value}"), .. response.GetProperty("fields").EnumerateArray().SelectMany(field => Facts(at, field))];
    }

    /// <summary>The facts of a field of the page, under the names the document gives them.</summary>
    private static IEnumerable<string> FactsOfPage(string within, JsonElement field, bool placed = true)
    {
        var at = within + " " + (placed ? field.GetProperty("place") + " " : string.Empty) + field.GetProperty("name");
        return [
            at + " required " + field.GetProperty("required"),
            .. TypeOf(at, field.GetProperty("type")),
            .. field.GetProperty("rules").EnumerateObject().Where(rule => rule.Value.ValueKind != JsonValueKind.Null && !(rule.Name == "values" && rule.Value.GetArrayLength() == 0)).Select(rule => $"{at} {rule.Name} {rule.Value.GetRawText()}"),
            .. field.TryGetProperty("meaning", out var meaning) && meaning.ValueKind == JsonValueKind.Object ? meaning.EnumerateObject().Select(said => $"{at} {said.Name} {said.Value.GetRawText()}") : []];
    }

    private static IEnumerable<string> Facts(string within, JsonElement field)
    {
        var at = within + " " + (field.TryGetProperty("place", out var place) ? place + " " : string.Empty) + field.GetProperty("name");
        return field.EnumerateObject().Where(member => member.Name is not ("name" or "place" or "argument"))
            .Select(member => $"{at} {member.Name} " + (member.Name is "required" or "type" or "items" or "format" or "unit" ? member.Value.ToString() : member.Value.GetRawText()));
    }

    private static IEnumerable<string> TypeOf(string at, JsonElement type) => type.ValueKind == JsonValueKind.Null
        ? []
        : type.EnumerateObject().Where(member => member.Value.ValueKind != JsonValueKind.Null).Select(member => $"{at} {(member.Name == "kind" ? "type" : member.Name)} {member.Value}");

    private static IEnumerable<string> Said(string at, JsonElement element, string name) =>
        element.TryGetProperty(name, out var said) && said.ValueKind != JsonValueKind.Null ? [$"{at} {name} {said}"] : [];
}
