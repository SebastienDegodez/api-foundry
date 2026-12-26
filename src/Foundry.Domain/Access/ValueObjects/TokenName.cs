using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The name a person gives a token to recognise it (A6.1: « poste de Karim »). Any language, any punctuation; only a name without letter
/// nor digit, a too long one or one holding a character nobody sees is none.
/// </summary>
public sealed record TokenName
{
    private const int Longest = 100;

    private TokenName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The name this text writes, without the spaces around it; none when it cannot be read.</summary>
    public static TokenName? Named(string? text) => IsLegible(text?.Trim()) ? new TokenName(text!.Trim()) : null;

    private static bool IsLegible(string? text) =>
        text is { Length: <= Longest } && text.EnumerateRunes().Any(Rune.IsLetterOrDigit) && !UnseenCharacters.IsIn(text);
}
