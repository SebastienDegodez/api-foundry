using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A number an observed call carries, read as a <see cref="BigDecimal"/> only when it is safe to (E2.16, §11 Données): at
/// most <see cref="LongestNumber"/> characters, an exponent <see cref="BigDecimal"/> can hold (<c>1e9999999999</c> cannot)
/// and a scale within <see cref="LargestScale"/> either way, so that no comparison works on a sender's billion-digit
/// number. Any other is no number Foundry compares, hence outside any bound or enumeration.
/// </summary>
internal static class ObservedNumber
{
    internal const int LongestNumber = 64;
    internal const int LargestScale = 1_000;

    /// <summary>The number the value holds; null when it is no number or no safe one.</summary>
    internal static BigDecimal? Of(ExampleValue value)
    {
        if (!value.IsNumber() || value.Json.Length > LongestNumber)
        {
            return null;
        }

        try
        {
            var number = new BigDecimal(value.Json);
            return WithinScale(number) ? number : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    // Math.Abs would leave int.MinValue negative: 1e2147483648 has that scale.
    private static bool WithinScale(BigDecimal number) => number.Scale >= -LargestScale && number.Scale <= LargestScale;
}
