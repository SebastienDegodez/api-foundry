namespace Foundry.Domain.Design;

/// <summary>How many observed calls a class holds, from 1: what its candidate stands for (E2.16).</summary>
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
}
