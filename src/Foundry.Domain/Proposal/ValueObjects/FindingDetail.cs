namespace Foundry.Domain.Proposal;

/// <summary>
/// What a check names in what it found: the unknown property, the operation key, the kind of secret, the parser's
/// message; empty when there is nothing to name.
/// </summary>
public sealed record FindingDetail(string Value)
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public string Value { get; } = Value ?? throw new ArgumentNullException(nameof(Value), "detail");
}
