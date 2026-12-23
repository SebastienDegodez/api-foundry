using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The path of an operation as a contract writes it, <c>/methods/{id}</c>, read by its segments: whatever the name of a parameter, <c>/methods/{}</c>.</summary>
internal sealed record PathTemplate(ValueList<PathSegment> Segments)
{
    internal static PathTemplate Of(OperationKey key) => new([.. AddressOf(key).Trim('/').Split('/').Select(PathSegment.Of)]);

    /// <summary>Whether the operation has a path; one of an Events API has a channel.</summary>
    internal static bool IsPath(OperationKey key) => AddressOf(key).StartsWith('/');

    internal static string VerbOf(OperationKey key) => key.Value[..key.Value.IndexOf(' ', StringComparison.Ordinal)];

    /// <summary>What follows the verb or the direction: the path, or the channel.</summary>
    internal static string AddressOf(OperationKey key) => key.Value[(key.Value.IndexOf(' ', StringComparison.Ordinal) + 1)..];

    /// <summary>Whether a text that writes this path does not write the other: it is longer, or fixes more of its segments.</summary>
    internal bool IsMorePreciseThan(PathTemplate other) =>
        Segments.Count > other.Segments.Count || (Segments.Count == other.Segments.Count && Fixed() > other.Fixed());

    /// <summary>Whether these segments write it from this one on.</summary>
    internal bool IsWrittenAt(IReadOnlyList<string> written, int place) =>
        place >= 0 && place + Segments.Count <= written.Count && Segments.Select((segment, index) => segment.Reads(written[place + index])).All(reads => reads);

    /// <summary>Whether these segments write it around this place, where a path of that many segments is written.</summary>
    internal bool IsWrittenAround(IReadOnlyList<string> written, int place, int count) =>
        Enumerable.Range(place + count - Segments.Count, Segments.Count - count + 1).Any(start => IsWrittenAt(written, start));

    private int Fixed() => Segments.Count(segment => !segment.IsOpen);
}

/// <summary>A segment of a path by its letters, <c>methods</c>, or what stands before and after its parameters: <c>v{version}</c>.</summary>
internal sealed record PathSegment(string Before, string? After)
{
    internal bool IsOpen => After is not null;

    internal static PathSegment Of(string segment)
    {
        var (open, close) = (segment.IndexOf('{', StringComparison.Ordinal), segment.LastIndexOf('}'));
        return open < 0 || close < open
            ? new(NameLetters.Of(segment), null)
            : new(NameLetters.Of(segment[..open]), NameLetters.Of(segment[(close + 1)..]));
    }

    /// <summary>Whether a written segment is this one: the same letters, or any value of its parameters.</summary>
    internal bool Reads(string written) => After is null
        ? written == Before
        : written.Length > Before.Length + After.Length && written.StartsWith(Before, StringComparison.Ordinal) && written.EndsWith(After, StringComparison.Ordinal);
}
