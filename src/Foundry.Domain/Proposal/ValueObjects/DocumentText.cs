namespace Foundry.Domain.Proposal;

/// <summary>The text of a document, as written.</summary>
public sealed record DocumentText(string Value)
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public string Value { get; } = Value ?? throw new ArgumentNullException(nameof(Value), "text");
}
