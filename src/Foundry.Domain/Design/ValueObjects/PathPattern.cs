using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A path pattern (<c>/orders/{orderId}</c>): fixed segments and named parameters, each name once (E2.8).</summary>
public sealed partial record PathPattern(ValueList<IPatternSegment> Segments)
{
    private const string Separator = "/";

    /// <summary>
    /// The pattern a text writes, its parameters named with that origin; refused with
    /// <see cref="PathPatternInvalidException"/> unless it starts with <c>/</c>, writes each parameter <c>{name}</c> with
    /// a valid name, and uses each name once.
    /// </summary>
    public static PathPattern Parse(string text, NamingOrigin origin)
    {
        if (!text.StartsWith(Separator, StringComparison.Ordinal) || DuplicateNames(text))
        {
            throw new PathPatternInvalidException(text);
        }

        return new PathPattern([.. text.Split(Separator).Select(segment => SegmentOf(segment, origin, text))]);
    }

    /// <summary>As people write it: <c>/orders/{orderId}</c>.</summary>
    public string Text() => string.Join(Separator, Segments.Select(segment => segment.Text));

    /// <summary>Its parameters, in path order.</summary>
    public IReadOnlyList<NamedSegment> NamedSegments() => [.. Segments.Select(segment => segment.Named()).OfType<NamedSegment>()];

    /// <summary>Whether the path fits it: as many segments, each fixed segment equal, each parameter one non-empty segment.</summary>
    public bool Fits(ObservedPath path)
    {
        PathSegments observed = path.Segments();
        return observed.Count() == Segments.Count && Enumerable.Range(0, Segments.Count).All(index => Segments[index].Fits(observed.At(index)));
    }

    internal int NamedCount() => NamedSegments().Count;

    /// <summary>
    /// Whether this pattern may stand for the proposed one in a person's correction: as many segments, each fixed one
    /// unchanged, each parameter renamed or written as its fixed segment, no name generic (E2.12).
    /// </summary>
    internal bool Corrects(PathPattern proposed) =>
        proposed.Segments.Count == Segments.Count
        && Enumerable.Range(0, Segments.Count).All(index => Segments[index].Corrects(proposed.Segments[index]))
        && !NamedSegments().Any(segment => segment.Name.Generic());

    /// <summary>The same pattern, a name it already used followed by its rank (<c>{cartId2}</c>).</summary>
    internal PathPattern WithDistinctNames() => new([.. Enumerable.Range(0, Segments.Count).Select(DistinctAt)]);

    private static IPatternSegment SegmentOf(string segment, NamingOrigin origin, string text)
    {
        Match parameter = Parameter().Match(segment);
        bool whole = parameter.Success && parameter.Index == 0 && parameter.Length == segment.Length;
        if (whole && ParameterName.Valid(parameter.Groups[1].Value))
        {
            return new NamedSegment(new ParameterName(parameter.Groups[1].Value), origin);
        }

        if (segment.Contains('{', StringComparison.Ordinal) || segment.Contains('}', StringComparison.Ordinal))
        {
            throw new PathPatternInvalidException(text);
        }

        return new FixedSegment(new PathSegment(segment));
    }

    private static bool DuplicateNames(string text)
    {
        var names = Parameter().Matches(text).Select(result => result.Groups[1].Value).ToList();
        return names.Distinct(StringComparer.Ordinal).Count() < names.Count;
    }

    private IPatternSegment DistinctAt(int index)
    {
        IPatternSegment segment = Segments[index];
        NamedSegment? named = segment.Named();
        long earlier = Segments.Take(index).Select(before => before.Named()).OfType<NamedSegment>()
            .Count(before => named is not null && named.Name.Equals(before.Name));
        return earlier == 0 || named is null ? segment : named.Ranked((int)earlier + 1);
    }

    [GeneratedRegex("\\{([^{}/]*)}", RegexOptions.CultureInvariant)]
    private static partial Regex Parameter();
}
