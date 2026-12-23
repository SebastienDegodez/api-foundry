namespace Foundry.Domain.Catalogue;

/// <summary>
/// The call of the trial of an example on the mock of its API (FR-104, FR-105): the address of the mock
/// (<see cref="MockAddress"/>, <c>{Microcks}/rest/{api}/{version}</c>), then the path and the query string of the request
/// of the example, and nowhere else: a path that would leave the mock is no call (<see cref="CallTarget"/>).
/// </summary>
public sealed record MockCall
{
    private MockCall(Uri address)
    {
        Address = address;
    }

    /// <summary>The address the call is sent to, under the address of the mock.</summary>
    public Uri Address { get; }

    /// <summary>The call of this path and this query string on <paramref name="mock"/>; none when it would leave the mock.</summary>
    public static MockCall? Of(MockAddress mock, string path, string query)
    {
        ArgumentNullException.ThrowIfNull(mock);
        return CallTarget.Under(mock.Value, path, query) is { } address ? new(address) : null;
    }
}
