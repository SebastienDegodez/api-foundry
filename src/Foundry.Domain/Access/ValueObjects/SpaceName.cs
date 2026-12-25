using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The name a team space is shown under (A2.2: « Équipe Paiements »), beside its identifier, which never changes. Any language,
/// any punctuation; only a name without letter nor digit, a too long one or one holding a character nobody sees is none. Two
/// spaces may have the same one: their identifier tells them apart.
/// </summary>
public sealed record SpaceName
{
    /// <summary>The longest name: it is read in a line of a list.</summary>
    private const int Longest = 100;

    private SpaceName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The name this text writes, without the spaces around it; none when it cannot be read.</summary>
    public static SpaceName? Named(string? text) => IsLegible(text?.Trim()) ? new SpaceName(text!.Trim()) : null;

    private static bool IsLegible(string? text) =>
        text is { Length: <= Longest } && text.EnumerateRunes().Any(Rune.IsLetterOrDigit) && !UnseenCharacters.IsIn(text);
}
