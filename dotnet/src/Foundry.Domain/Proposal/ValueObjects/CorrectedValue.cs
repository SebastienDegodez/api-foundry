namespace Foundry.Domain.Proposal;

/// <summary>
/// The value a person writes in place of another (E5.1), as JSON text (<c>0.10</c>, <c>"SOLD_OUT"</c>); a text that
/// is not JSON is a string. Never blank: removing a value is not a correction.
/// </summary>
public sealed record CorrectedValue(string Text)
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public string Text { get; } = string.IsNullOrWhiteSpace(Text)
        ? throw new ArgumentException("A correction writes a value", nameof(Text))
        : Text;
}
