using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The values the contract admits for a field (FR-501): those it lists (<c>enum</c>), none when it lists none, and the bounds of a number.</summary>
public sealed record CallableValues(ValueList<string> Listed, CallableRange Range)
{
    /// <summary>Refuses a text the contract does not admit, naming what it admits.</summary>
    internal void Require(string field, string text)
    {
        if (Listed.Count > 0 && !Listed.Contains(text))
        {
            throw new CallArgumentRefusedException(CallArgumentFlaw.NotListed, "--" + field, string.Join(", ", Listed));
        }
        Range.Require(field, text);
    }
}

/// <summary>The bounds the contract gives a number, each none when it gives none.</summary>
public sealed record CallableRange(CallableBound? Minimum, CallableBound? Maximum)
{
    internal void Require(string field, string text)
    {
        if (Read(text) is not { } number)
        {
            return;
        }
        if (Minimum is { } least && !least.Admits(number, -1))
        {
            throw new CallArgumentRefusedException(CallArgumentFlaw.TooLow, "--" + field, least.Value);
        }
        if (Maximum is { } most && !most.Admits(number, 1))
        {
            throw new CallArgumentRefusedException(CallArgumentFlaw.TooHigh, "--" + field, most.Value);
        }
    }

    internal static decimal? Read(string text) =>
        decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) ? number : null;
}

/// <summary>A bound as the contract writes it (<c>99999999</c>), and whether it is exclusive.</summary>
public sealed record CallableBound(string Value, bool Exclusive)
{
    /// <summary>Whether the number does not lie beyond the bound, on the side of <paramref name="beyond"/> (-1 under it, 1 over it); a bound that is no number refuses nothing.</summary>
    internal bool Admits(decimal number, int beyond) =>
        CallableRange.Read(Value) is not { } bound || (number.CompareTo(bound) != beyond && !(Exclusive && number == bound));
}
