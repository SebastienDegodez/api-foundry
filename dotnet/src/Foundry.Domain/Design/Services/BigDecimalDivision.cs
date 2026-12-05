using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What the design code asks of <see cref="BigDecimal"/> beyond its own members: Java <c>BigDecimal.remainder</c>.</summary>
internal static class BigDecimalDivision
{
    /// <summary>The remainder of the division of the number by the divisor: <c>number - integerQuotient * divisor</c>, the sign of the number.</summary>
    internal static BigDecimal Remainder(this BigDecimal number, BigDecimal divisor) =>
        number.Subtract(number.Divide(divisor, 0, RoundingMode.Down).Multiply(divisor));

    /// <summary>Whether the divisor divides the number exactly: a zero remainder.</summary>
    internal static bool IsMultipleOf(this BigDecimal number, BigDecimal divisor) => number.Remainder(divisor).Signum() == 0;
}
