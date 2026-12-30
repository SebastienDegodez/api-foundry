namespace Foundry.Application.Catalogue;

/// <summary>
/// The accesses that open an operation in the words of its page (webui <c>accesses.ts</c>), from what the pass kept of each
/// (<c>http bearer</c>, <c>apiKey header X-Api-Key</c>, two asked for at once joined by <c> + </c>), those an AsyncAPI contract adds included.
/// </summary>
internal static class AccessWords
{
    private const string Prefix = "ui.operations.access.";

    /// <summary>« Clé dans l'en-tête X-Api-Key ou Jeton porteur (en-tête Authorization) », then « ou aucune » when the operation opens without any.</summary>
    internal static Phrase Choice(IReadOnlyList<string> accesses, bool optional) =>
        Phrase.Separated(Word("or"), [.. accesses.Select(AllOf), .. optional ? [Word("noneOf")] : (Phrase[])[]]);

    /// <summary>What these accesses let a person read that the contract may name elsewhere: the name of a key, that of an undefined scheme, the header of a token.</summary>
    internal static IEnumerable<string> NamesIn(IReadOnlyList<string> accesses) =>
        accesses.SelectMany(access => access.Split(" + ")).Select(Cut).Select(scheme => scheme.Kind switch
        {
            "http" => scheme.Detail.Equals("bearer", StringComparison.OrdinalIgnoreCase) ? "Authorization" : scheme.Detail,
            "apiKey" => Cut(scheme.Detail).Detail,
            _ => scheme.Detail,
        });

    private static Phrase AllOf(string access) => Phrase.Separated(Word("and"), [.. access.Split(" + ").Select(One)]);

    private static Phrase One(string scheme)
    {
        var (kind, rest) = Cut(scheme);
        return kind switch
        {
            "http" => Http(rest),
            "apiKey" => Key(scheme, Cut(rest)),
            "oauth2" or "openIdConnect" or "mutualTLS" => Word(kind),
            "userPassword" or "X509" or "symmetricEncryption" or "asymmetricEncryption" or "plain" or "scramSha256" or "scramSha512" or "gssapi" => Word(kind),
            "undefined" => Word(kind, rest),
            _ => scheme,
        };
    }

    private static Phrase Http(string scheme) => scheme.ToUpperInvariant() switch
    {
        "BEARER" => Word("bearer"),
        "BASIC" => Word("basic"),
        _ => Word("http", scheme),
    };

    private static Phrase Key(string scheme, (string Place, string Name) key) =>
        key.Place is "header" or "query" or "cookie" or "user" or "password" ? Word("key." + key.Place, key.Name) : scheme;

    private static (string Kind, string Detail) Cut(string text) => text.IndexOf(' ', StringComparison.Ordinal) is > 0 and var space ? (text[..space], text[(space + 1)..]) : (text, string.Empty);

    private static Phrase Word(string key, params Phrase[] parameters) => Phrase.Label(Prefix + key, parameters);
}
