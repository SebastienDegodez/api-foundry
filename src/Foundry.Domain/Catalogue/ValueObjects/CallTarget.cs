namespace Foundry.Domain.Catalogue;

/// <summary>
/// The address of a call under the address of the target it is sent to, the mock (<see cref="MockCall"/>) or the recette
/// (<see cref="RecetteCall"/>), and nowhere else. A path that would leave the target makes no address: one that is not a path
/// under it (an absolute address, <c>//</c>, a backslash), that climbs out of it (a <c>.</c> or <c>..</c> segment, written
/// plain or escaped), or that hides a separator (an escaped <c>/</c> or <c>\</c>, a <c>?</c> or <c>#</c>, a control character).
/// </summary>
internal static class CallTarget
{
    private static readonly string[] HiddenSeparators = ["%2f", "%5c", "?", "#", "\\"];

    /// <summary>The address of this path and this query string under <paramref name="target"/>; none when it would leave it.</summary>
    public static Uri? Under(string target, string path, string query)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(query);
        if (!StaysUnder(path) || query.Contains('#', StringComparison.Ordinal) || query.Any(char.IsControl))
        {
            return null;
        }

        // A target without a path is written with a final slash, which the path brings.
        var root = new Uri(target, UriKind.Absolute).AbsoluteUri.TrimEnd('/');
        var address = new Uri(root + path + (query.Length == 0 ? string.Empty : "?" + query), UriKind.Absolute);
        return address.AbsoluteUri.StartsWith(root + "/", StringComparison.Ordinal) ? address : null;
    }

    private static bool StaysUnder(string path) =>
        path.StartsWith('/')
        && !path.StartsWith("//", StringComparison.Ordinal)
        && !path.Any(char.IsControl)
        && !HiddenSeparators.Any(separator => path.Contains(separator, StringComparison.OrdinalIgnoreCase))
        && !path.Split('/').Select(Uri.UnescapeDataString).Any(segment => segment is "." or "..");
}
