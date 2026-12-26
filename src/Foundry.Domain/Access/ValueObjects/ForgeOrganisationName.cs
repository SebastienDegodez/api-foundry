using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The name an administrator gives an organisation they declare (<c>contoso</c>), so that people recognise it. Foundry does not check it at
/// the forge: the identifier alone is trusted. A text without letter nor digit, too long or holding a character nobody sees is no name.
/// </summary>
public sealed record ForgeOrganisationName
{
    /// <summary>The longest name: it is read in a line of a list.</summary>
    private const int Longest = 100;

    private ForgeOrganisationName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The name this text writes, without the spaces around it; none when it cannot be read.</summary>
    public static ForgeOrganisationName? Named(string? text) => IsLegible(text?.Trim()) ? new ForgeOrganisationName(text!.Trim()) : null;

    /// <summary>Whether both write one name: Azure DevOps does not tell them apart by their case.</summary>
    public bool IsSameAs(ForgeOrganisationName other) => string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);

    private static bool IsLegible(string? text) =>
        text is { Length: <= Longest } && text.EnumerateRunes().Any(Rune.IsLetterOrDigit) && !UnseenCharacters.IsIn(text);
}
