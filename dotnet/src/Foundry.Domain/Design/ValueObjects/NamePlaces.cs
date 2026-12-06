namespace Foundry.Domain.Design;

/// <summary>
/// The places where a word, not only a segment holding a digit, is a value (E2.8): paths otherwise alike whose segment
/// at one place, never the last, right after a word in the plural, takes at least <see cref="DistinctWords"/> distinct
/// words (<c>/users/alice/profile</c>, <c>/users/bob/profile</c>, <c>/users/carol/profile</c>) share one pattern, that
/// place variable, so that a name such as <c>alice</c> is never a fixed segment of a proposed pattern.
/// </summary>
internal sealed class NamePlaces
{
    internal const int DistinctWords = 3;

    private readonly HashSet<string> shapes;

    private NamePlaces(IEnumerable<string> shapes)
    {
        this.shapes = [.. shapes];
    }

    /// <summary>The places these paths show.</summary>
    internal static NamePlaces Of(IReadOnlyList<PathSegments> paths)
    {
        var words = new Dictionary<string, HashSet<string>>();
        foreach (var (path, index) in paths.SelectMany(path => WordPlaces(path).Select(index => (path, index))))
        {
            Remember(words, path.ShapeWith(index), path.At(index).Text);
        }

        return new NamePlaces(words.Where(entry => entry.Value.Count >= DistinctWords).Select(entry => entry.Key));
    }

    /// <summary>The shape the path shares its pattern with.</summary>
    internal string Shape(PathSegments path) => Place(path) is { } place ? path.ShapeWith(place) : path.Shape();

    /// <summary>Whether the segment at that index is a value of the path.</summary>
    internal bool Variable(PathSegments path, int index) => path.At(index).Variable() || Place(path) == index;

    private static void Remember(Dictionary<string, HashSet<string>> words, string shape, string word)
    {
        if (!words.TryGetValue(shape, out var seen))
        {
            seen = [];
            words[shape] = seen;
        }

        if (seen.Count < DistinctWords)
        {
            seen.Add(word);
        }
    }

    private int? Place(PathSegments path) =>
        WordPlaces(path).Where(index => shapes.Contains(path.ShapeWith(index))).Select(index => (int?)index).FirstOrDefault();

    /// <summary>
    /// The words that may be values: never the last segment, and only right after a word in the plural, the collection
    /// they name an item of (<c>users</c> in <c>/users/alice/profile</c>); never a first segment nor one after a
    /// version, so that <c>/users/1</c> and <c>/orders/2</c>, or <c>/api/users/search</c> and <c>/api/orders/search</c>,
    /// stay apart.
    /// </summary>
    private static IEnumerable<int> WordPlaces(PathSegments path) =>
        Enumerable.Range(1, Math.Max(1, path.Count() - 1) - 1).Where(index => path.At(index).Word() && Collection(path.At(index - 1)));

    private static bool Collection(PathSegment segment) => segment.Word() && PluralEnding.SingularOf(segment.Text) != segment.Text;
}
