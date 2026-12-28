using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// A number or an integer that respects every declared constraint (PRD §9): its minimum and maximum, exclusive or
/// not, and its <c>multipleOf</c>; a number without step has two decimals. A side without bound spans one hundred
/// steps from the other, or from 1 when neither is declared. A boundary value is left to <c>boundary.values</c> whenever the
/// range holds another number, so that the two techniques do not send the same request.
/// </summary>
internal static class NumberValues
{
    private const decimal Cent = 0.01m;
    private const decimal Span = 99m;

    /// <summary>The drawn number and the two next ones: a range has two boundary values at most, so one of three numbers is none.</summary>
    private const int Candidates = 3;

    /// <summary>A value within the range as JSON; none for another type, an empty range or a step that is not positive.</summary>
    internal static string? Within(SchemaSpecification schema, IDraws draws)
    {
        var type = schema.Type;
        var range = schema.Range;
        var integer = type.IsInteger();
        if (!type.IsNumeric())
        {
            return null;
        }
        var step = range.MultipleOf ?? (integer ? decimal.One : Cent);
        if (step <= 0 || (integer && step % 1 != 0))
        {
            return null;
        }
        decimal? lowest = range.Minimum is { } minimum ? Lowest(minimum, step) : null;
        decimal? highest = range.Maximum is { } maximum ? Highest(maximum, step) : null;
        var low = lowest ?? (highest is { } top ? top - Span : decimal.Ceiling(decimal.One / step));
        var high = highest ?? low + Span;
        if (low > high)
        {
            return null;
        }
        var count = high - low + 1;
        var drawn = Modulo(draws.AnyLong(), count);
        var candidates = Enumerable.Range(0, Candidates).Select(next => step * (low + ((drawn + next) % count))).ToList();
        var value = candidates.Where(candidate => !range.IsOnBoundary(candidate)).DefaultIfEmpty(candidates[0]).First();
        return (integer ? decimal.Truncate(value) : value).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The smallest multiple of the step the minimum allows, as a count of steps.</summary>
    private static decimal Lowest(NumericBound minimum, decimal step)
    {
        var onTheBound = minimum.Value % step == 0;
        var multiple = decimal.Ceiling(minimum.Value / step);
        return minimum.Exclusive && onTheBound ? multiple + 1 : multiple;
    }

    /// <summary>The largest multiple of the step the maximum allows, as a count of steps.</summary>
    private static decimal Highest(NumericBound maximum, decimal step)
    {
        var onTheBound = maximum.Value % step == 0;
        var multiple = decimal.Floor(maximum.Value / step);
        return maximum.Exclusive && onTheBound ? multiple - 1 : multiple;
    }

    /// <summary>The remainder of the draw by the count, never negative.</summary>
    private static decimal Modulo(long dividend, decimal modulus)
    {
        var remainder = dividend % modulus;
        return remainder < 0 ? remainder + modulus : remainder;
    }
}
