namespace Foundry.Domain.Access;

/// <summary>
/// The name an administrator gives an organisation they declare (<c>contoso</c>), so that people recognise it. Foundry does not check it at
/// the forge: the identifier alone is trusted. It only takes what Azure DevOps takes for the name of an organisation: letters of the English
/// alphabet, digits and hyphens, a letter or a digit at both ends, so that two names people cannot tell apart are never two names.
/// </summary>
public sealed record ForgeOrganisationName
{
    /// <summary>The longest name of an organisation of Azure DevOps.</summary>
    private const int Longest = 49;

    private ForgeOrganisationName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The name this text writes, without the spaces around it; none when Azure DevOps would refuse it.</summary>
    public static ForgeOrganisationName? Named(string? text) => IsAllowed(text?.Trim()) ? new ForgeOrganisationName(text!.Trim()) : null;

    /// <summary>Whether both write one name: Azure DevOps does not tell them apart by their case.</summary>
    public bool IsSameAs(ForgeOrganisationName other) => string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);

    private static bool IsAllowed(string? text) =>
        text is { Length: > 0 and <= Longest } && char.IsAsciiLetterOrDigit(text[0]) && char.IsAsciiLetterOrDigit(text[^1])
        && text.All(character => char.IsAsciiLetterOrDigit(character) || character == '-');
}
