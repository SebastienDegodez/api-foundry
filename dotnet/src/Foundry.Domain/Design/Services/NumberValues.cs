using Foundry.Domain.SharedKernel;
using System.Globalization;
using System.Numerics;

namespace Foundry.Domain.Design;

/// <summary>
/// A number or an integer that respects every declared constraint (PRD §9): its minimum and maximum, exclusive or
/// not, and its <c>multipleOf</c>; a number without step has two decimals. A side without bound spans one hundred
/// steps from the other, or from 1 when neither is declared.
/// </summary>
internal static class NumberValues
{
    private const string IntegerName = "integer";
    private const string NumberName = "number";
    private static readonly BigDecimal Cent = new("0.01");
    private static readonly BigInteger Span = new(99);

    /// <summary>A value within the range as JSON; none for another type, an empty range or a step that is not positive.</summary>
    internal static string? Within(SchemaSpecification schema, IDraws draws)
    {
        var type = schema.Type;
        var range = schema.Range;
        var integer = IntegerName == type.Name;
        if (!integer && NumberName != type.Name)
        {
            return null;
        }
        var step = range.MultipleOf ?? (integer ? BigDecimal.One : Cent);
        if (step.Signum() <= 0 || (integer && step.StripTrailingZeros().Scale > 0))
        {
            return null;
        }
        BigInteger? lowest = range.Minimum is { } minimum ? Lowest(minimum, step) : null;
        BigInteger? highest = range.Maximum is { } maximum ? Highest(maximum, step) : null;
        var low = lowest ?? (highest is { } top ? top - Span : BigDecimal.One.Divide(step, 0, RoundingMode.Ceiling).ToBigInteger());
        var high = highest ?? low + Span;
        if (low > high)
        {
            return null;
        }
        var count = high - low + BigInteger.One;
        var multiple = low + Modulo(new BigInteger(draws.AnyLong()), count);
        var value = step.Multiply(new BigDecimal(multiple, 0));
        return integer
            ? value.ToBigInteger().ToString(CultureInfo.InvariantCulture)
            : value.SetScale(Math.Max(step.Scale, 0), RoundingMode.Unnecessary).ToPlainString();
    }

    /// <summary>The smallest multiple of the step the minimum allows.</summary>
    private static BigInteger Lowest(NumericBound minimum, BigDecimal step)
    {
        var onTheBound = minimum.Value.IsMultipleOf(step);
        var multiple = minimum.Value.Divide(step, 0, RoundingMode.Ceiling).ToBigInteger();
        return minimum.Exclusive && onTheBound ? multiple + BigInteger.One : multiple;
    }

    /// <summary>The largest multiple of the step the maximum allows.</summary>
    private static BigInteger Highest(NumericBound maximum, BigDecimal step)
    {
        var onTheBound = maximum.Value.IsMultipleOf(step);
        var multiple = maximum.Value.Divide(step, 0, RoundingMode.Floor).ToBigInteger();
        return maximum.Exclusive && onTheBound ? multiple - BigInteger.One : multiple;
    }

    /// <summary>Java <c>BigInteger.mod</c>: never negative.</summary>
    private static BigInteger Modulo(BigInteger dividend, BigInteger modulus)
    {
        var remainder = BigInteger.Remainder(dividend, modulus);
        return remainder.Sign < 0 ? remainder + modulus : remainder;
    }
}
