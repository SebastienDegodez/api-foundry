namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The seed of a team's generations, as written in its configuration (E1.7). Shared kernel: Team context reads it,
/// Test design's generators draw from it.
/// </summary>
public sealed record Seed
{
    /// <summary>The reason given when a seed is blank.</summary>
    public const string Blank = "blank-seed";

    public Seed(string value)
    {
        Value = string.IsNullOrWhiteSpace(value) ? throw new ArgumentException(Blank, nameof(value)) : value;
    }

    public string Value { get; }
}
