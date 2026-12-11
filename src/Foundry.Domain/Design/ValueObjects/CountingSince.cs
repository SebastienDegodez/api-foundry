namespace Foundry.Domain.Design;

/// <summary>
/// Since when traffic counts count (FR-102, FR-103): the start of the replica that counted them, or of the oldest replica
/// of a sum. The window of the counts never reaches before it.
/// </summary>
public sealed record CountingSince(DateTimeOffset Start)
{
    /// <summary>The earlier of this start and that one.</summary>
    internal CountingSince Earliest(CountingSince other) => new(new[] { Start, other.Start }.Min());
}
