namespace Foundry.Domain.Catalogue;

/// <summary>
/// The call of a trial to the mock of an API (FR-105, EP-001-S08): the address of the mock, then the route of the request of
/// the example, its path and its query string. It never leaves the mock: a route that is not a path under it (an absolute
/// address, <c>//</c>, a segment <c>.</c> or <c>..</c>, escaped or not, a backslash, a fragment) gives no call.
/// </summary>
public sealed record MockCall
{
    private MockCall(Uri address)
    {
        Address = address;
    }

    /// <summary>The address the trial is sent to.</summary>
    public Uri Address { get; }

    /// <summary>The call of the mock at <paramref name="mock"/> with this route; none when the route would leave the mock.</summary>
    public static MockCall? Of(Uri mock, ExampleRoute route)
    {
        ArgumentNullException.ThrowIfNull(mock);
        ArgumentNullException.ThrowIfNull(route);
        var root = mock.AbsoluteUri.TrimEnd('/');
        if (!IsPathUnder(route.Path) || route.Query.Contains('#', StringComparison.Ordinal))
        {
            return null;
        }

        return Uri.TryCreate(root + route.Path + QueryOf(route.Query), UriKind.Absolute, out var address) && address.AbsoluteUri.StartsWith(root + "/", StringComparison.Ordinal)
            ? new MockCall(address)
            : null;
    }

    private static bool IsPathUnder(string path) =>
        path.StartsWith('/') && !path.Contains("//", StringComparison.Ordinal) && !path.Contains('\\', StringComparison.Ordinal)
        && !path.Contains('?', StringComparison.Ordinal) && !path.Contains('#', StringComparison.Ordinal)
        && path.Split('/').All(segment => Uri.UnescapeDataString(segment) is not ("." or ".."));

    private static string QueryOf(string query) => query.Length == 0 ? string.Empty : "?" + query;
}
