namespace Foundry.Domain.Proposal;

/// <summary>The address of a pull request on its forge, as the forge gave it (E1.5).</summary>
public sealed record PullRequestAddress(string Value)
{
    public string Value { get; } = Value ?? throw new ArgumentNullException(nameof(Value), "address");
}
