using System.Text.Json.Nodes;
using Foundry.Infrastructure.ExampleCorrection;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// Where an edited value sits in an example (E5.5): its root, the request or response body (<c>request.body</c>), one
/// parameter (<c>request.parameters.name</c>) or one header (<c>request.headers.name</c>), the content or one header of a message (<c>eventMessage.payload</c>), and the names and indexes inside that root (<c>customer.email</c>,
/// <c>tags[0]</c>).
/// </summary>
internal sealed record ValuePlace(IReadOnlyList<string> Root, IReadOnlyList<ExampleSegment> Inside)
{
    private static readonly string[] Named = ["parameters", "headers"];

    /// <summary>The place a path names; <see langword="null"/> when it names no body, parameter nor header.</summary>
    internal static ValuePlace? Of(string path)
    {
        var segments = ExampleSegment.Of(path);
        var rootSize = segments.Count > 1 && Named.Contains(segments[1].Name) ? 3 : 2;
        if (segments.Count < rootSize || segments.Take(rootSize).Any(segment => segment.IsIndex))
        {
            return null;
        }

        return new ValuePlace([.. segments.Take(rootSize).Select(segment => segment.Name!)], [.. segments.Skip(rootSize)]);
    }

    /// <summary><c>request.body</c>, <c>response.body</c>, <c>request.parameters</c>, <c>request.headers</c>, <c>eventMessage.payload</c> or <c>eventMessage.headers</c>.</summary>
    internal string Kind => Root[0] + "." + Root[1];

    /// <summary>The parameter's or the header's name, for such a root.</summary>
    internal string Parameter => Root[^1];

    /// <summary>Whether the edited value is the root itself: a parameter, or a whole body.</summary>
    internal bool IsRoot => Inside.Count == 0;

    /// <summary>The name of the edited member, for a value inside its root.</summary>
    internal ExampleSegment Member => Inside[^1];

    /// <summary>Whether a location of the validator (a JSON pointer) lies at the edited value or under it.</summary>
    internal bool Holds(string location)
    {
        var steps = Steps(location);
        return steps.Count >= Inside.Count && Inside.Select((segment, index) => segment.Names(steps[index])).All(same => same);
    }

    /// <summary>Whether a location of the validator is the object that holds the edited member.</summary>
    internal bool IsParentOf(string location)
    {
        var steps = Steps(location);
        return !IsRoot && steps.Count == Inside.Count - 1 && Inside.Take(Inside.Count - 1).Select((segment, index) => segment.Names(steps[index])).All(same => same);
    }

    /// <summary>The location below the edited value, as a path (<c>email</c>, <c>[0].name</c>), the lists read in <paramref name="value"/>.</summary>
    internal string Below(string location, JsonNode? value)
    {
        var text = new System.Text.StringBuilder();
        var node = value;
        foreach (var step in Steps(location).Skip(Inside.Count))
        {
            text.Append(node is JsonArray ? "[" + step + "]" : (text.Length == 0 ? string.Empty : ".") + step);
            node = node is JsonArray list && int.TryParse(step, out var index) && index < list.Count ? list[index] : (node as JsonObject)?[step];
        }

        return text.ToString();
    }

    /// <summary>The example's node at this place's root; <see langword="null"/> when the example has none.</summary>
    internal JsonNode? RootOf(JsonNode? example) =>
        Root.Aggregate(example, (node, name) => (node as JsonObject)?[name]);

    /// <summary>The steps of a JSON pointer, unescaped.</summary>
    internal static IReadOnlyList<string> Steps(string pointer) =>
        pointer.Length == 0
            ? []
            : [.. pointer.TrimStart('/').Split('/').Select(step => step.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal))];
}
