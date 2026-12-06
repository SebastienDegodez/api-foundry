using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// How many times a part of a pattern repeats: <c>?</c>, <c>*</c>, <c>+</c>, <c>{n}</c>, <c>{n,}</c> or <c>{n,m}</c>, a lazy
/// or possessive mark ignored. An unbounded repetition writes at most three more; a repetition writes at most
/// <see cref="Longest"/> times, and one that must write more is not read.
/// </summary>
internal sealed record Repetition
{
    internal const int Longest = 1000;
    private const int UnboundedExtra = 3;
    private const int Radix = 10;

    internal Repetition(int minimum, int maximum)
    {
        Minimum = maximum < minimum || minimum > Longest ? throw new UnsupportedPatternException() : minimum;
        Maximum = Math.Min(maximum, Longest);
    }

    internal int Minimum { get; }

    internal int Maximum { get; }

    /// <summary>The repetition that comes next, read; null when no quantifier does.</summary>
    internal static Repetition? Read(PatternCursor cursor)
    {
        var repetition = Quantifier(cursor);
        if (repetition is not null)
        {
            SkipMark(cursor);
        }

        return repetition;
    }

    /// <summary>The number of times to write, drawn from the field's draws.</summary>
    internal int Count(IDraws draws) => Minimum + draws.Below(Maximum - Minimum + 1);

    private static Repetition? Quantifier(PatternCursor cursor)
    {
        if (cursor.Skip('?'))
        {
            return new Repetition(0, 1);
        }

        if (cursor.Skip('*'))
        {
            return new Repetition(0, UnboundedExtra);
        }

        if (cursor.Skip('+'))
        {
            return new Repetition(1, 1 + UnboundedExtra);
        }

        return cursor.Skip('{') ? Braces(cursor.UpTo('}')) : null;
    }

    /// <summary><c>n</c>, <c>n,</c> or <c>n,m</c>, as written between braces.</summary>
    private static Repetition Braces(string counts)
    {
        var bounds = counts.Split(',');
        var minimum = Number(bounds[0]);
        if (bounds.Length == 1)
        {
            return new Repetition(minimum, minimum);
        }

        var maximum = PlainText.Strip(bounds[1]);
        return new Repetition(minimum, maximum.Length == 0 ? minimum + UnboundedExtra : Number(maximum));
    }

    /// <summary>A whole number, an optional sign and ASCII digits between blanks; a <see cref="FormatException"/> or an <see cref="OverflowException"/> else.</summary>
    private static int Number(string text) =>
        int.Parse(text, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);

    private static void SkipMark(PatternCursor cursor)
    {
        if (!cursor.Skip('?'))
        {
            cursor.Skip('+');
        }
    }
}
