using System.Globalization;
using System.Text.RegularExpressions;

namespace Foundry.Infrastructure.ExampleCorrection;

/// <summary>
/// One step of the path of a value in an example (E5.1, E5.5): a member's name, or a list's index. <c>response.body[0].name</c>
/// is <c>response</c>, <c>body</c>, <c>[0]</c>, <c>name</c>.
/// </summary>
internal readonly partial record struct ExampleSegment(string? Name, int Index)
{
    /// <summary>Whether the step is a list's index.</summary>
    internal bool IsIndex => Name is null;

    /// <summary>The steps of a path; an index too large for a list reads as one past any list's end.</summary>
    internal static IReadOnlyList<ExampleSegment> Of(string path) =>
        [.. Pattern().Matches(path).Select(match => match.Groups["name"].Success
            ? new ExampleSegment(match.Groups["name"].Value, -1)
            : new ExampleSegment(null, int.TryParse(match.Groups["index"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var index) ? index : int.MaxValue))];

    /// <summary>Whether the step names this place of a JSON pointer: the same name, or the same index.</summary>
    internal bool Names(string pointerSegment) =>
        IsIndex ? pointerSegment == Index.ToString(CultureInfo.InvariantCulture) : pointerSegment == Name;

    [GeneratedRegex(@"(?<name>[^.\[\]]+)|\[(?<index>[0-9]+)\]", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
