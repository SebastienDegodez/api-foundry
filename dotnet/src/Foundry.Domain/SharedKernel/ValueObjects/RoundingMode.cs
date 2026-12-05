namespace Foundry.Domain.SharedKernel;

/// <summary>How a <see cref="BigDecimal"/> drops the digits it cannot keep: the eight modes of Java's <c>RoundingMode</c>. Shared kernel.</summary>
public enum RoundingMode
{
    /// <summary>Away from zero.</summary>
    Up,

    /// <summary>Towards zero.</summary>
    Down,

    /// <summary>Towards positive infinity.</summary>
    Ceiling,

    /// <summary>Towards negative infinity.</summary>
    Floor,

    /// <summary>Towards the nearest neighbour, away from zero when both are as near.</summary>
    HalfUp,

    /// <summary>Towards the nearest neighbour, towards zero when both are as near.</summary>
    HalfDown,

    /// <summary>Towards the nearest neighbour, the even one when both are as near.</summary>
    HalfEven,

    /// <summary>No rounding: an <see cref="ArithmeticException"/> when digits would be lost.</summary>
    Unnecessary,
}
