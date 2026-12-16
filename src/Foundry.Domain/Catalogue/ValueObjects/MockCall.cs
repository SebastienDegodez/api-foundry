namespace Foundry.Domain.Catalogue;

/// <summary>
/// The call of the trial of an example on the mock of its API (FR-104, FR-105): the address of the mock
/// (<see cref="MockAddress"/>, <c>{Microcks}/rest/{api}/{version}</c>), then the path and the query string of the request
/// of the example, and nowhere else. A path that would leave the mock is no call: one that is not a path under it (an
/// absolute address, <c>//</c>, a backslash), that climbs out of it (a <c>.</c> or <c>..</c> segment, written plain or
/// escaped), or that hides a separator (an escaped <c>/</c> or <c>\</c>, a <c>?</c> or <c>#</c>, a control character).
/// </summary>
public sealed record MockCall
{
    private static readonly string[] HiddenSeparators = ["%2f", "%5c", "?", "#", "\\"];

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
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(query);
        if (!StaysUnder(path) || query.Contains('#', StringComparison.Ordinal) || query.Any(char.IsControl))
        {
            return null;
        }

        var root = Written(new Uri(mock.Value, UriKind.Absolute));
        var address = new Uri(root + path + (query.Length == 0 ? string.Empty : "?" + query), UriKind.Absolute);
        return Written(address).StartsWith(root + "/", StringComparison.Ordinal) ? new(address) : null;
    }

    private static string Written(Uri address) => address.AbsoluteUri;

    private static bool StaysUnder(string path) =>
        path.StartsWith('/')
        && !path.StartsWith("//", StringComparison.Ordinal)
        && !path.Any(char.IsControl)
        && !HiddenSeparators.Any(separator => path.Contains(separator, StringComparison.OrdinalIgnoreCase))
        && !path.Split('/').Select(Uri.UnescapeDataString).Any(segment => segment is "." or "..");
}
