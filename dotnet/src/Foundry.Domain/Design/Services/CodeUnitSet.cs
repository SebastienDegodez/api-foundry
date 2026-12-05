using System.Collections;
using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// A set of UTF-16 code units, the meaning of a Java character class once read: unions, intersections and complements
/// are plain set operations here, and the class written back for .NET is a list of ranges (no subtraction, no nesting).
/// </summary>
internal sealed class CodeUnitSet
{
    private const int Size = 0x10000;
    private const string MatchesNothing = "(?!)";

    private readonly BitArray members;

    private CodeUnitSet(BitArray members)
    {
        this.members = members;
    }

    internal static CodeUnitSet Empty => new(new BitArray(Size));

    /// <summary>The code units from <paramref name="first"/> to <paramref name="last"/>.</summary>
    internal static CodeUnitSet Range(char first, char last) => Where(unit => unit >= first && unit <= last);

    /// <summary>The code units of the text.</summary>
    internal static CodeUnitSet Of(string text) => Where(text.Contains);

    /// <summary>The code units of the predicate.</summary>
    internal static CodeUnitSet Where(Func<char, bool> predicate) =>
        new(new BitArray(Enumerable.Range(0, Size).Select(unit => predicate((char)unit)).ToArray()));

    internal bool IsEmpty => !members.Cast<bool>().Any(member => member);

    internal CodeUnitSet Union(CodeUnitSet other) => new(new BitArray(members).Or(other.members));

    internal CodeUnitSet Intersect(CodeUnitSet other) => new(new BitArray(members).And(other.members));

    internal CodeUnitSet Complement() => new(new BitArray(members).Not());

    /// <summary>
    /// The .NET character class of the set (<c>[0-9]</c>), or of what the set leaves out (<c>[^0-9]</c>); a class that
    /// can match nothing is <c>(?!)</c>. Units other than ASCII letters, digits and <c>_</c> are written <c>\uXXXX</c>.
    /// </summary>
    internal string Class(bool negated) => (negated, IsEmpty) switch
    {
        (false, true) => MatchesNothing,
        (true, true) => "[\\u0000-\\uFFFF]",
        (true, false) when Complement().IsEmpty => MatchesNothing,
        _ => (negated ? "[^" : "[") + string.Concat(Ranges().Select(Written)) + "]",
    };

    private static string Written((int First, int Last) range) =>
        range.First == range.Last ? Unit(range.First) : Unit(range.First) + "-" + Unit(range.Last);

    private static string Unit(int unit) =>
        unit is >= '0' and <= '9' or >= 'A' and <= 'Z' or >= 'a' and <= 'z' or '_' ? ((char)unit).ToString() : "\\u" + unit.ToString("X4", CultureInfo.InvariantCulture);

    private IEnumerable<(int First, int Last)> Ranges() =>
        Enumerable.Range(0, Size).Where(unit => members[unit] && (unit == 0 || !members[unit - 1])).Select(first => (first, EndOfRun(first)));

    private int EndOfRun(int first) =>
        Enumerable.Range(first, Size - first).TakeWhile(unit => members[unit]).Last();
}
