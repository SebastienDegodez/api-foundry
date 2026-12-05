namespace Foundry.Domain.Contract;

/// <summary>A line of a contract, counted from 1: where a finding points in its artifact (E1.19).</summary>
public sealed record Line
{
    /// <summary>The reason given when a line number is below 1.</summary>
    public const string StartsAtOne = "line-starts-at-one";

    public Line(int number)
    {
        Number = number >= 1 ? number : throw new ArgumentOutOfRangeException(nameof(number), StartsAtOne);
    }

    public int Number { get; }
}
