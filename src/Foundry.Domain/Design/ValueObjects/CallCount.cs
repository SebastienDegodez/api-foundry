namespace Foundry.Domain.Design;

/// <summary>
/// How many observed calls something holds, from 1: what a candidate stands for (E2.16), or what the traffic counts of an
/// operation, a field or a divergence add up to (FR-102, FR-103).
/// </summary>
public sealed record CallCount
{
    /// <summary>The reason code of a count below one.</summary>
    public const string BelowOne = "call-count-below-one";

    public CallCount(int value)
    {
        Value = value < 1 ? throw new ArgumentException(BelowOne, nameof(value)) : value;
    }

    public int Value { get; }

    internal static CallCount One() => new(1);

    internal CallCount PlusOne() => new(Value + 1);

    /// <summary>These calls and those of another count together.</summary>
    internal CallCount Plus(CallCount other) => new(Value + other.Value);
}
