using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// How the secret of a person is given to a recette (FR-502), as the contract declares it: in this header, after this scheme.
/// A Bearer token, which OAuth 2 and OpenID Connect ask for too, or an API key in a header; nothing else: a key in an address
/// is written in the logs of every server it crosses.
/// </summary>
public sealed record RecetteAccess
{
    private const string Authorization = "Authorization";
    private const string KeyInHeader = "apiKey header ";
    private const string NamePunctuation = "!#$%&'*+-.^_`|~";

    /// <summary>The ways a contract asks for a Bearer token.</summary>
    private static readonly string[] BearerSchemes = ["http bearer", "oauth2", "openIdConnect"];

    /// <summary>The headers of the command line itself.</summary>
    private static readonly string[] OwnHeaders = ["Accept", "Content-Type"];

    private readonly string scheme;

    private RecetteAccess(string header, string scheme)
    {
        Header = header;
        this.scheme = scheme;
    }

    /// <summary>The header that carries the secret.</summary>
    public string Header { get; }

    /// <summary>The value of that header for this secret.</summary>
    public string ValueFor(RecetteSecret secret)
    {
        ArgumentNullException.ThrowIfNull(secret);
        return secret.After(scheme);
    }

    /// <summary>The access this security of a contract asks for; none when the command line cannot give it.</summary>
    internal static RecetteAccess? Of(string written)
    {
        if (BearerSchemes.Contains(written, StringComparer.OrdinalIgnoreCase))
        {
            return new(Authorization, "Bearer ");
        }

        return written.StartsWith(KeyInHeader, StringComparison.OrdinalIgnoreCase) && IsHeader(written[KeyInHeader.Length..])
            ? new(written[KeyInHeader.Length..], string.Empty)
            : null;
    }

    private static bool IsHeader(string name) =>
        name.Length > 0
        && name.All(character => char.IsAsciiLetterOrDigit(character) || NamePunctuation.Contains(character, StringComparison.Ordinal))
        && !OwnHeaders.Contains(name, StringComparer.OrdinalIgnoreCase)
        && !new CallableSpot(CallPlace.Header, name).IsNeverSent();
}
