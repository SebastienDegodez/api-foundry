namespace Foundry.Domain.Catalogue;

/// <summary>
/// The call of a trial to the mock of an API (FR-105, EP-001-S08): the address of the mock (<c>/rest/{api}/{version}</c> of
/// Microcks), then the path and the query string of the request of the example. It stays under the mock: a path that is
/// not one under it (an absolute address, one that starts with <c>//</c>, a <c>..</c> or <c>.</c> segment, written or
/// escaped, a <c>\</c>, a <c>?</c> or a <c>#</c> in the path, a <c>#</c> in the query string) gives no call.
/// </summary>
public sealed record MockCall
{
    private const char Separator = '/';

    /// <summary>The characters a path under the mock never holds: a <c>\</c>, a <c>?</c> or a <c>#</c>.</summary>
    private const string Outside = "\\?#";

    private static readonly string[] DotSegments = [".", ".."];

    private MockCall(Uri address)
    {
        Address = address;
    }

    /// <summary>The address the trial calls: the mock, the path and the query string of the request.</summary>
    public Uri Address { get; }

    /// <summary>The call of this request to the mock at <paramref name="mock"/>; none when its path or its query string would leave the mock.</summary>
    public static MockCall? Within(Uri mock, RequestAddress request)
    {
        ArgumentNullException.ThrowIfNull(mock);
        ArgumentNullException.ThrowIfNull(request);
        var written = mock.AbsoluteUri.TrimEnd(Separator) + request.Path + Query(request.Query);
        return StaysUnder(request) && Uri.TryCreate(written, UriKind.Absolute, out var address) && Under(mock, address) ? new MockCall(address) : null;
    }

    private static string Query(string query) => query.Length == 0 ? string.Empty : "?" + query;

    private static bool StaysUnder(RequestAddress request) =>
        request.Path.StartsWith(Separator) && !request.Path.StartsWith("//", StringComparison.Ordinal)
        && !request.Path.Any(IsOutside) && !request.Query.Contains('#', StringComparison.Ordinal)
        && !request.Path.Split(Separator).Any(IsDotSegment);

    private static bool IsOutside(char character) => Outside.Contains(character, StringComparison.Ordinal);

    private static bool IsDotSegment(string segment) => DotSegments.Contains(Uri.UnescapeDataString(segment));

    private static bool Under(Uri mock, Uri address) =>
        address.GetLeftPart(UriPartial.Authority) == mock.GetLeftPart(UriPartial.Authority)
        && address.AbsolutePath.StartsWith(mock.AbsolutePath.TrimEnd(Separator) + Separator, StringComparison.Ordinal);
}
