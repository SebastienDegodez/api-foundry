using System.Text;

namespace Foundry.Domain.Proposal;

/// <summary>The kebab-case code of an enum constant, as Java's <c>name().toLowerCase().replace('_', '-')</c> wrote it.</summary>
internal static class EnumCodes
{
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
