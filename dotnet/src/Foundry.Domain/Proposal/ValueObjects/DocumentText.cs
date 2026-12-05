namespace Foundry.Domain.Proposal;

/// <summary>The text of a document, as written.</summary>
public sealed record DocumentText(string Value)
{
    public string Value { get; } = Value ?? throw new ArgumentNullException(nameof(Value), "text");
}
