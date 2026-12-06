namespace Foundry.Domain.Proposal;

/// <summary>A commit a forge names: the head a merge expects, or the commit a merge made (E4.3); never blank.</summary>
public sealed record MergeCommit(string Value)
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public string Value { get; } = string.IsNullOrWhiteSpace(Value)
        ? throw new ArgumentException("A commit has an identifier", nameof(Value))
        : Value;
}
