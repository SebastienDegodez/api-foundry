namespace Foundry.Domain.Design;

/// <summary>
/// The observed paths of one shape that no contract names (E2.8): they share one pattern, each variable place named
/// from the values all of them took.
/// </summary>
internal sealed class SimilarPaths
{
    private readonly IReadOnlyList<PathSegments> paths;
    private readonly NamePlaces places;

    internal SimilarPaths(IEnumerable<PathSegments> paths, NamePlaces places)
    {
        this.paths = [.. paths];
        this.places = places;
    }

    /// <summary>
    /// Their pattern: each variable place named after the first dictionary holding one of its values, else after the
    /// word before it; the fixed segments as they are.
    /// </summary>
    internal PathPattern Named(NamingDictionaries dictionaries) =>
        new PathPattern([.. Enumerable.Range(0, First().Count()).Select(index => SegmentAt(index, dictionaries))]).WithDistinctNames();

    private IPatternSegment SegmentAt(int index, NamingDictionaries dictionaries) =>
        places.Variable(First(), index) ? ParameterAt(index, dictionaries) : new FixedSegment(First().At(index));

    private NamedSegment ParameterAt(int index, NamingDictionaries dictionaries) =>
        dictionaries.NameOf([.. paths.Select(path => path.At(index))]) ?? First().NamedAfterWordBefore(index);

    private PathSegments First() => paths[0];
}
