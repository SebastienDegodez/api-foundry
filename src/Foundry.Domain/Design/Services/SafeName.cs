using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether a text taken from a hostile contract or feature may be written into a workflow document: not too long, no
/// control character or quote, not shaped like a secret, not reading as a value (§11 Données).
/// </summary>
internal static partial class SafeName
{
    /// <summary><c>\p{Cntrl}</c> is the ASCII control characters, found anywhere in the text.</summary>
    [GeneratedRegex(@"[\x00-\x1F\x7F'""\\]", RegexOptions.CultureInvariant)]
    private static partial Regex Unwritable { get; }

    internal static bool Writable(string text) => Writable(text, NamedValue.Longest);

    internal static bool Writable(string text, int longest) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= longest && !Unwritable.IsMatch(text)
        && !SecretShapes.Shown(text) && !ValueLikeName.Reads(text);
}
