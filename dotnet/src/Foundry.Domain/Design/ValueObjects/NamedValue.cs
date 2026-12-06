using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A value a divergence may name, as JSON, or none when it is withheld (E2.9, §11 Données): a value is named only when
/// it is a scalar JSON value (never an object nor an array, where anything may travel) of at most
/// <see cref="Longest"/> characters, not masked by its sender (<see cref="MaskedText"/>), without the shape of a
/// secret, its field and it written as a key and its value on one line (<see cref="SecretShapes"/>), on a field whose
/// name, in any case and without its separators, holds no credential word (<c>newPassword2</c>, <c>clientsecret</c>,
/// <c>x-api-key</c>) and none of whose words, in camel case or between <c>.</c>, <c>_</c> or <c>-</c>, is a short
/// credential word (<c>userPwd</c>, <c>card.cvv</c>). A header value, a query value and a path value are never named.
/// </summary>
internal sealed record NamedValue(string? Json)
{
    internal const int Longest = 64;

    internal static NamedValue Withheld() => new((string?)null);

    /// <summary>The value of a body field, named when it may be.</summary>
    internal static NamedValue Of(string field, ExampleValue value) =>
        new(Nameable(field, value) ? value.Json : null);

    /// <summary>
    /// Whether the field holds a credential word anywhere in its name (<c>password1</c>), or one of its words, or two
    /// words in a row, singular or plural, is a short one (<c>pin</c>, <c>otp</c>) that within a longer word means
    /// nothing (<c>shipping</c>, <c>options</c>).
    /// </summary>
    internal static bool Credential(string field) => new CredentialName(field).IsCredential();

    private static bool Nameable(string field, ExampleValue value) =>
        value.Json.Length <= Longest
        && !value.Json.StartsWith('{') && !value.Json.StartsWith('[')
        && !MaskedText.Masks(value) && !Credential(field)
        && !SecretShapes.Shown(field + ": " + value.Text());
}
