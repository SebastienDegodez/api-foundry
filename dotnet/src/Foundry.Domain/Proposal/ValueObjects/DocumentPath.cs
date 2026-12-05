namespace Foundry.Domain.Proposal;

/// <summary>Where a document is: a file path, the contract's name, or a part of the pull request.</summary>
public sealed record DocumentPath(string Value)
{
    public string Value { get; } = Value ?? throw new ArgumentNullException(nameof(Value), "path");
}
