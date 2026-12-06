using System.Globalization;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A set of UTF-16 code units, the meaning of a Java character class once read: unions, intersections and complements
/// are plain set operations here, and the class written back for .NET is a list of ranges (no subtraction, no nesting).
/// Java reads code points: <see cref="Supplementary"/> tells whether the set holds the code points above U+FFFF too (a
/// complement does, unless the set held them all), and such a set is written so that it takes a surrogate pair whole.
/// </summary>
internal sealed class CodeUnitSet
{
    /// <summary>One whole surrogate pair (a code point above U+FFFF).</summary>
    internal const string SurrogatePair = @"[\uD800-\uDBFF][\uDC00-\uDFFF]";

    private const int Size = 0x10000;
    private const int WordBits = 64;
    private const string MatchesNothing = "(?!)";

    private readonly ulong[] words;

    private CodeUnitSet(ulong[] words, bool supplementary)
    {
        this.words = words;
        Supplementary = supplementary;
    }

    /// <summary>Whether the set holds the code points above U+FFFF (written back as any surrogate pair).</summary>
    internal bool Supplementary { get; }

    internal static CodeUnitSet Empty => new(new ulong[Size / WordBits], false);

    /// <summary>The code units from <paramref name="first"/> to <paramref name="last"/>.</summary>
    internal static CodeUnitSet Range(char first, char last) => Build(Enumerable.Range(first, last - first + 1));

    /// <summary>The code units of the text.</summary>
    internal static CodeUnitSet Of(string text) => Build(text.Select(unit => (int)unit));

    /// <summary>The code units of the predicate.</summary>
    internal static CodeUnitSet Where(Func<char, bool> predicate) =>
        Build(Enumerable.Range(0, Size).Where(unit => predicate((char)unit)));

    /// <summary>Every code unit and every code point above (<c>.</c> with <c>(?s)</c>).</summary>
    internal static CodeUnitSet Everything => Empty.Complement();

    internal bool IsEmpty => words.All(word => word == 0);

    internal CodeUnitSet Union(CodeUnitSet other) =>
        new(words.Zip(other.words, (left, right) => left | right).ToArray(), Supplementary || other.Supplementary);

    internal CodeUnitSet Intersect(CodeUnitSet other) =>
        new(words.Zip(other.words, (left, right) => left & right).ToArray(), Supplementary && other.Supplementary);

    internal CodeUnitSet Complement() => new(words.Select(word => ~word).ToArray(), !Supplementary);

    /// <summary>The set with the other case of every ASCII letter it holds: Java's <c>(?i)</c> without <c>u</c> folds ASCII only.</summary>
    internal CodeUnitSet AsciiCaseClosure() => Union(Shifted('a', 'z', -32)).Union(Shifted('A', 'Z', 32));

    private CodeUnitSet Shifted(char first, char last, int offset) =>
        Build(Enumerable.Range(first, last - first + 1).Where(Has).Select(unit => unit + offset));

    /// <summary>
    /// The .NET pattern of the set, or of what the set leaves out when <paramref name="negated"/>: a class (<c>[0-9]</c>,
    /// <c>[^0-9]</c>), <c>(?!)</c> for a set that matches nothing, and for a set with supplementary code points a choice of
    /// a whole surrogate pair or one unit that is not the start of a pair. Units other than ASCII letters, digits and
    /// <c>_</c> are written <c>\uXXXX</c>.
    /// </summary>
    internal string Class(bool negated)
    {
        var effective = negated ? Complement() : this;
        var body = negated && !IsEmpty && !effective.IsEmpty ? "[^" + Listed() + "]" : effective.Plain();
        return !effective.Supplementary ? body
            : effective.IsEmpty ? "(?:" + SurrogatePair + ")"
            : "(?:" + SurrogatePair + "|(?!" + SurrogatePair + ")" + body + ")";
    }

    private string Plain() => IsEmpty ? MatchesNothing : "[" + Listed() + "]";

    private string Listed() => string.Concat(Ranges().Select(Written));

    private static string Written((int First, int Last) range) =>
        range.First == range.Last ? Unit(range.First) : Unit(range.First) + "-" + Unit(range.Last);

    private static string Unit(int unit) =>
        unit is >= '0' and <= '9' or >= 'A' and <= 'Z' or >= 'a' and <= 'z' or '_' ? ((char)unit).ToString() : "\\u" + unit.ToString("X4", CultureInfo.InvariantCulture);

    private static CodeUnitSet Build(IEnumerable<int> units)
    {
        var bits = new ulong[Size / WordBits];
        foreach (var unit in units)
        {
            bits[unit / WordBits] |= 1UL << (unit % WordBits);
        }

        return new CodeUnitSet(bits, false);
    }

    private bool Has(int unit) => (words[unit / WordBits] & (1UL << (unit % WordBits))) != 0;

    private IEnumerable<(int First, int Last)> Ranges()
    {
        var first = Next(true, 0);
        while (first < Size)
        {
            var end = Next(false, first);
            yield return (first, end - 1);
            first = Next(true, end);
        }
    }

    /// <summary>The first unit from <paramref name="from"/> on that is in the set (or out of it), <see cref="Size"/> when none; whole words are skipped.</summary>
    private int Next(bool member, int from)
    {
        var position = from;
        while (position < Size && Has(position) != member)
        {
            position += words[position / WordBits] == (member ? 0UL : ulong.MaxValue) ? WordBits - (position % WordBits) : 1;
        }

        return position;
    }
}
