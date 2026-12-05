namespace Foundry.Domain.Proposal;

/// <summary>
/// What a check names in what it found: the unknown property, the operation key, the kind of secret, the parser's
/// message; empty when there is nothing to name.
/// </summary>
public sealed record FindingDetail(string Value)
{
    public string Value { get; } = Value ?? throw new ArgumentNullException(nameof(Value), "detail");
}
