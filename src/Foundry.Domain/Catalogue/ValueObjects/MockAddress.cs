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

    private static string Segment(string text) => Uri.EscapeDataString(text).Replace("%20", "+", StringComparison.Ordinal);
}
