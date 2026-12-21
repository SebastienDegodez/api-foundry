namespace Foundry.Domain.Catalogue;

/// <summary>
/// The OIDC issuer that federates the identities of a partner company (FR-603), <c>https://login.lumenbank.example</c>: the
/// one key that ties an identity to its company. Two writings of one address are one issuer, so that an issuer written
/// otherwise is never taken for another: the scheme and the host in lower case, without the default port, the final dot of
/// the host nor the final slash of the path; the path is compared as it is, never by its start.
/// </summary>
public sealed record PartnerIssuer
{
    private PartnerIssuer(string value)
    {
        Value = value;
    }

    /// <summary>The address, as two issuers are compared.</summary>
    public string Value { get; }

    /// <summary>Whether the issuer is reached by <c>https</c>.</summary>
    public bool IsSecure => Value.StartsWith("https:", StringComparison.Ordinal);

    /// <summary>
    /// The issuer this text names; refused with <see cref="PartnerIssuerUnreadableException"/> when it is no address of an
    /// issuer: an absolute <c>http</c> or <c>https</c> address, without credentials, query nor fragment.
    /// </summary>
    public static PartnerIssuer Of(string? text) => Read(text) ?? throw new PartnerIssuerUnreadableException();

    /// <summary>The issuer this text names, as the claim <c>iss</c> of an identity does; none when it is no address of an issuer.</summary>
    public static PartnerIssuer? Read(string? text) =>
        Uri.TryCreate(text?.Trim(), UriKind.Absolute, out var address) && IsIssuer(address) ? new PartnerIssuer(Written(address)) : null;

    private static bool IsIssuer(Uri address) =>
        (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp)
        && address.UserInfo.Length == 0
        && address.OriginalString.IndexOfAny(['?', '#']) < 0;

    private static string Written(Uri address) =>
        new UriBuilder(address.Scheme, address.IdnHost.TrimEnd('.'), address.IsDefaultPort ? -1 : address.Port, address.AbsolutePath).ToString().TrimEnd('/');
}
