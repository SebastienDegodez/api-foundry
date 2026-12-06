namespace Foundry.Domain.Design;

/// <summary>
/// Whether a name an observed call gives, a query parameter, a response header or a body member, may be listed (§11
/// Données): plain (letters, digits, <c>_</c>, <c>-</c>, <c>.</c>, <c>$</c>), at most <see cref="Longest"/> characters,
/// without the shape of a secret, not reading as a value (<see cref="ValueLikeName"/>: an email, a UUID, a number, a key
/// or a token). Any other is counted, never listed.
/// </summary>
internal static class ObservedName
{
    internal const int Longest = 64;

    internal static bool Listable(string name) => Plain(name) && !SecretShapes.Shown(name) && !ValueLikeName.Reads(name);

    /// <summary>The expression <c>[A-Za-z0-9_.$-]{1,64}</c>, whole.</summary>
    private static bool Plain(string name) =>
        name.Length is >= 1 and <= Longest && name.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '.' or '$' or '-');
}
