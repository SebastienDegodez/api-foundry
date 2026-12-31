using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The address of the mock of an API in Microcks (FR-105), as Microcks serves its mocks: the address of Microcks as the
/// browser reaches it, then <c>/rest/</c>, or <c>/graphql/</c>, the name of the API and its version, each a segment of a path: a space is written
/// <c>+</c>, and the signs a segment may hold stay as they are, for Microcks finds no mock where they are escaped
/// (« https://microcks.acme.internal/rest/Orders+&amp;+Payments/2.3.0 »).
/// </summary>
public sealed record MockAddress
{
    /// <summary>The signs a segment of a path holds unescaped (RFC 3986), less <c>+</c>, which Microcks reads as a space, and <c>;</c>, which opens a parameter of the segment.</summary>
    private const string SegmentSigns = "!$&'()*,:=@";

    private MockAddress(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The address of the mock of this API in the Microcks at this address.</summary>
    public static MockAddress Of(Uri microcks, ApiIdentity api) => Under(microcks, "/rest/", api);

    /// <summary>The address of the mock of this GraphQL API, which answers every query and mutation, in the Microcks at this address.</summary>
    public static MockAddress OfGraphQl(Uri microcks, ApiIdentity api) => Under(microcks, "/graphql/", api);

    /// <summary>
    /// The address of a mock as the catalogue serves it, for the command line to call (FR-502); none when it is not an
    /// absolute http or https address of a path alone: no user, no query string, no fragment.
    /// </summary>
    public static MockAddress? Served(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var served) && served is { Scheme: "http" or "https", UserInfo: "", Query: "", Fragment: "" }
            ? new(served.AbsoluteUri.TrimEnd('/'))
            : null;

    private static MockAddress Under(Uri microcks, string root, ApiIdentity api)
    {
        ArgumentNullException.ThrowIfNull(microcks);
        ArgumentNullException.ThrowIfNull(api);
        return new(microcks.AbsoluteUri.TrimEnd('/') + root + Segment(api.Name.Value) + "/" + Segment(api.Version.Value));
    }

    private static string Segment(string text) =>
        SegmentSigns.Aggregate(Uri.EscapeDataString(text), (written, sign) => written.Replace(Uri.HexEscape(sign), sign.ToString(), StringComparison.Ordinal))
            .Replace("%20", "+", StringComparison.Ordinal);
}
