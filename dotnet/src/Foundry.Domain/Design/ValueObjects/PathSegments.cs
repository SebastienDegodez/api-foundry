namespace Foundry.Domain.Design;

/// <summary>The segments of an observed path, in order: a first-class collection (E2.8).</summary>
internal sealed class PathSegments
{
    private const string Separator = "/";
    private const string Any = "{}";

    private readonly IReadOnlyList<PathSegment> segments;

    internal PathSegments(IEnumerable<PathSegment> segments)
    {
        this.segments = [.. segments];
    }

    internal int Count() => segments.Count;

    internal PathSegment At(int index) => segments[index];

    /// <summary>
    /// The path with each variable segment written <c>{}</c>: the paths of one shape share their pattern unless a
    /// contract names them.
    /// </summary>
    internal string Shape() => string.Join(Separator, segments.Select(segment => segment.Variable() ? Any : segment.Text));

    /// <summary>Its shape with the segment at that index also written <c>{}</c>.</summary>
    internal string ShapeWith(int index) =>
        string.Join(Separator, Enumerable.Range(0, Count()).Select(position => position == index || At(position).Variable() ? Any : At(position).Text));

    /// <summary>The segment at that index named after the nearest word before it (<c>carts</c> → <c>cartId</c>), <c>id</c> with none.</summary>
    internal NamedSegment NamedAfterWordBefore(int index)
    {
        PathSegment? word = Enumerable.Range(0, Math.Max(index, 0)).Reverse().Select(position => segments[position]).FirstOrDefault(segment => segment.Word());
        return word is not null
            ? new NamedSegment(ParameterName.After(word), NamingOrigin.PreviousSegment(word.Text))
            : new NamedSegment(ParameterName.Identifier, NamingOrigin.PreviousSegment(""));
    }
}
