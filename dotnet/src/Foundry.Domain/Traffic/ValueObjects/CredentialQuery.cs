using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// The query parameters that carry a credential (§11 Données, E2.17), by their name without case, once percent-decoded:
/// the names that are always one, <c>access_token</c>, <c>api_key</c>, <c>apikey</c>, <c>X-Amz-Signature</c>,
/// <c>X-Amz-Credential</c> and <c>X-Amz-Security-Token</c>, and those the contracts of the team space declare as an
/// <c>apiKey</c> security scheme <c>in: query</c>. A name as common as <c>code</c>, <c>key</c> or <c>token</c> is not one
/// unless a contract declares it, so that an ordinary query does not refuse a file browsers never mask. A recording
/// refuses a credential parameter whose value, decoded, is not masked as a credential header's is, and keeps none of
/// them.
/// </summary>
public sealed partial record CredentialQuery
{
    private const char And = '&';

    private static readonly string[] Always =
        ["access_token", "api_key", "apikey", "x-amz-signature", "x-amz-credential", "x-amz-security-token"];

    public CredentialQuery(IEnumerable<string> names)
    {
        Names = names.Select(name => PlainText.LowerCaseRoot(PlainText.Strip(name))).Where(name => name.Length > 0)
            .ToHashSet(StringComparer.Ordinal);
    }

    public IReadOnlySet<string> Names { get; }

    /// <summary>The names that are always a credential.</summary>
    public static CredentialQuery Standard() => new(Always);

    /// <summary>These names too, as the contracts declare them.</summary>
    public CredentialQuery Declaring(IEnumerable<string> declared) => new(Names.Concat(declared));

    /// <summary>The names of the credential parameters of the query whose value is not masked.</summary>
    internal IEnumerable<string> Exposed(string? query) =>
        Parameters(query).Where(Carries).Where(parameter => !CredentialHeader.IsMasked(Decoded(Value(parameter)))).Select(Name);

    /// <summary>The same query without its credential parameters; none when nothing is left.</summary>
    internal string? WithoutCredentials(string? query) =>
        query is null ? null : Kept(string.Join(And, Parameters(query).Where(parameter => !Carries(parameter))));

    public bool Equals(CredentialQuery? other) => other is not null && Names.SetEquals(other.Names);

    public override int GetHashCode() => Names.Order(StringComparer.Ordinal).Aggregate(0, HashCode.Combine);

    private static string? Kept(string kept) => kept.Length == 0 ? null : kept;

    private static IEnumerable<string> Parameters(string? query) =>
        (query ?? string.Empty).Split(And).Where(parameter => parameter.Length > 0);

    private bool Carries(string parameter) => Names.Contains(Name(parameter));

    private static string Name(string parameter) => PlainText.LowerCaseRoot(PlainText.Strip(Decoded(parameter.Split('=', 2)[0])));

    private static string Value(string parameter) => parameter.Split('=', 2) is [_, var value] ? value : string.Empty;

    /// <summary>
    /// Percent-decoded as UTF-8, <c>+</c> a space, leniently: a bad escape keeps the text as written (Java's
    /// <c>URLDecoder</c>).
    /// </summary>
    private static string Decoded(string text) =>
        BadEscape().IsMatch(text) ? text : Escapes().Replace(text.Replace('+', ' '), escapes => Utf8(escapes.Value));

    private static string Utf8(string escapes) =>
        Encoding.UTF8.GetString([.. escapes.Split('%', StringSplitOptions.RemoveEmptyEntries)
            .Select(hexadecimal => byte.Parse(hexadecimal, NumberStyles.HexNumber, CultureInfo.InvariantCulture))]);

    [GeneratedRegex("%(?![0-9A-Fa-f]{2})", RegexOptions.CultureInvariant)]
    private static partial Regex BadEscape();

    [GeneratedRegex("(?:%[0-9A-Fa-f]{2})+", RegexOptions.CultureInvariant)]
    private static partial Regex Escapes();
}
