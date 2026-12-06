using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether a text taken from a hostile contract or feature may be written into a workflow document: not too long, no
/// control character or quote, not shaped like a secret, not reading as a value (§11 Données).
/// </summary>
internal static class SafeName
{
    internal static bool Writable(string text) => Writable(text, NamedValue.Longest);

    internal static bool Writable(string text, int longest) =>
        !PlainText.IsBlank(text) && text.Length <= longest && !text.Any(Unwritable)
        && !SecretShapes.Shown(text) && !ValueLikeName.Reads(text);

    /// <summary>Java <c>[\p{Cntrl}'"\\]</c>: an ASCII control character, a quote or a backslash.</summary>
    private static bool Unwritable(char character) => character is < ' ' or '\u007F' or '\'' or '"' or '\\';
}
