namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A character class of a glob, <c>[abc]</c>, <c>[a-z]</c> or, negated, <c>[!0-9]</c>: one character of a folder name,
/// among its ranges or, negated, outside them.
/// </summary>
internal sealed class GlobCharacterClass : IGlobToken
{
    /// <summary>The reason given when a class holds no character.</summary>
    public const string Empty = "character-class-is-empty";

    private const char Negation = '!';
    private const char RangeMark = '-';
    private const char Separator = '/';

    private readonly IReadOnlyList<GlobCharacterRange> ranges;
    private readonly bool negated;

    public GlobCharacterClass(IEnumerable<GlobCharacterRange> ranges, bool negated)
    {
        this.ranges = [.. ranges];
        this.negated = negated;
        if (this.ranges.Count == 0)
        {
            throw new ArgumentException(Empty, nameof(ranges));
        }
    }

    public bool Repeats => false;

    /// <summary>The class written between <c>[</c> and <c>]</c>.</summary>
    public static GlobCharacterClass Of(string body)
    {
        var negated = body.Length > 0 && body[0] == Negation;
        return new GlobCharacterClass(Ranges(negated ? body[1..] : body), negated);
    }

    public bool Accepts(char character) =>
        character != Separator && ranges.Any(range => range.Holds(character)) != negated;

    private static List<GlobCharacterRange> Ranges(string members)
    {
        List<GlobCharacterRange> ranges = [];
        var index = 0;
        while (index < members.Length)
        {
            index = AddRange(members, index, ranges);
        }
        return ranges;
    }

    private static int AddRange(string members, int index, List<GlobCharacterRange> ranges)
    {
        var range = index + 2 < members.Length && members[index + 1] == RangeMark;
        ranges.Add(new GlobCharacterRange(members[index], members[range ? index + 2 : index]));
        return index + (range ? 3 : 1);
    }
}
