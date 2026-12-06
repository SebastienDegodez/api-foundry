using System.Text;

namespace Foundry.Domain.Design;

/// <summary>The written form of a Java enum constant of Test design: <c>RequireDecision</c> reads <c>require-decision</c>.</summary>
internal static class DesignCodes
{
    /// <summary>
    /// The constant in lower case, a <c>-</c> before each upper-case letter but the first, as Java's
    /// <c>name().toLowerCase(Locale.ROOT).replace('_', '-')</c> writes it.
    /// </summary>
    internal static string Kebab(string constant)
    {
        StringBuilder code = new();
        foreach (char letter in constant)
        {
            code.Append(char.IsAsciiLetterUpper(letter) && code.Length > 0 ? "-" : "").Append(char.ToLowerInvariant(letter));
        }

        return code.ToString();
    }
}
