using System.Text.RegularExpressions;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Whether a field name names a credential (§11 Données): the name, in any case and without its separators, holds a
/// credential word anywhere (<c>newPassword2</c>, <c>clientsecret</c>, <c>x-api-key</c>, <c>password.value</c>), or one
/// of its words between separators ends with <c>pwd</c> (<c>userpwd</c>, <c>loginpwd</c>, never across words such as
/// <c>setup wdio</c>), or one of its words, or two words in a row, in camel case or between <c>.</c>, <c>_</c> or
/// <c>-</c>, singular or plural, is a short credential word (<c>userPwd</c>, <c>card.cvv</c>) that within a longer word
/// means nothing (<c>shipping</c>, <c>options</c>). Shared by the divergences a person reads and the values a team
/// memory learns.
/// </summary>
public sealed partial record CredentialName(string Field)
{
    private const string Plural = "s";
    private const string GluedPwd = "pwd";

    private static readonly IReadOnlyList<string> Credentials =
    [
        "password", "passwd", "secret", "token", "apikey", "authorization", "cookie", "credential", "privatekey",
        "passphrase", "accesskey",
    ];

    private static readonly HashSet<string> ShortCredentials =
        new HashSet<string>(["pin", "pwd", "otp", "cvv", "cvc", "ssn"], StringComparer.Ordinal);

    /// <summary>Whether this field name names a credential.</summary>
    public bool IsCredential()
    {
        var name = Separators().Replace(Field, "").ToLowerInvariant();
        return Credentials.Any(name.Contains) || HasGluedPwd() || HasShortCredential();
    }

    private bool HasGluedPwd() =>
        Separators().Split(Field).Select(word => word.ToLowerInvariant()).Any(word => word.EndsWith(GluedPwd, StringComparison.Ordinal));

    private bool HasShortCredential()
    {
        var words = Words().Split(Field).Select(word => word.ToLowerInvariant()).ToArray();
        var pairs = Enumerable.Range(1, Math.Max(0, words.Length - 1)).Select(end => words[end - 1] + words[end]);
        return words.Concat(pairs).Any(Names);
    }

    private static bool Names(string word) =>
        ShortCredentials.Contains(word)
        || (word.EndsWith(Plural, StringComparison.Ordinal) && ShortCredentials.Contains(word[..^1]));

    [GeneratedRegex("[^A-Za-z0-9]+")]
    private static partial Regex Separators();

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|[^A-Za-z0-9]+")]
    private static partial Regex Words();
}
