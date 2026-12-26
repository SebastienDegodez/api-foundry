namespace Foundry.Domain.Access;

/// <summary>
/// The identifier Azure DevOps gives an organisation for ever, <c>7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913</c>: what tells one from another
/// (EP-007), whereas its name changes.
/// </summary>
public sealed record ForgeOrganisationId
{
    private ForgeOrganisationId(Guid value)
    {
        Value = value;
    }

    public Guid Value { get; }

    /// <summary>The identifier in its one writing: lower case, with its hyphens.</summary>
    public string Text => Value.ToString("D");

    /// <summary>The identifier this text writes, whatever its case and the spaces around it; none for any other text, one with only zeros included, nor one .NET would read as another identifier (<c>0x8e</c>).</summary>
    public static ForgeOrganisationId? Read(string? text) =>
        Guid.TryParseExact(text?.Trim(), "D", out var value) && value != Guid.Empty ? new ForgeOrganisationId(value).WhenWritten(text!.Trim()) : null;

    private ForgeOrganisationId? WhenWritten(string text) => string.Equals(Text, text, StringComparison.OrdinalIgnoreCase) ? this : null;
}
