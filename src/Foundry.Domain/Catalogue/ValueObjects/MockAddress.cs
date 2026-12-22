using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The address of the mock of an API in Microcks (FR-105), as Microcks serves its mocks: the address of Microcks as the
/// browser reaches it, then <c>/rest/</c>, the name of the API and its version, each escaped as a segment of a path, a
/// space written <c>+</c> as Microcks writes it (« https://microcks.acme.internal/rest/acme-payments/2.3.0 »).
/// </summary>
public sealed record MockAddress
{
    private MockAddress(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The address of the mock of this API in the Microcks at this address.</summary>
    public static MockAddress Of(Uri microcks, ApiIdentity api)
    {
        ArgumentNullException.ThrowIfNull(microcks);
        ArgumentNullException.ThrowIfNull(api);
        return new(microcks.AbsoluteUri.TrimEnd('/') + "/rest/" + Segment(api.Name.Value) + "/" + Segment(api.Version.Value));
    }

    /// <summary>
    /// The address of a mock as the catalogue serves it, for the command line to call (FR-502); none when it is not an
    /// absolute http or https address of a path alone: no user, no query string, no fragment.
    /// </summary>
    public static MockAddress? Served(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var served) && served.Scheme is "http" or "https" && served.UserInfo.Length + served.Query.Length + served.Fragment.Length == 0
            ? new(served.AbsoluteUri.TrimEnd('/'))
            : null;

    private static string Segment(string text) => Uri.EscapeDataString(text).Replace("%20", "+", StringComparison.Ordinal);
}
