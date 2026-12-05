using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>A commit a forge names: the head a merge expects, or the commit a merge made (E4.3); never blank.</summary>
public sealed record MergeCommit(string Value)
{
    public string Value { get; } = PlainText.IsBlank(Value)
        ? throw new ArgumentException("A commit has an identifier", nameof(Value))
        : Value;
}
