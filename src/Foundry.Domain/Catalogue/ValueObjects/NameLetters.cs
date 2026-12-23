namespace Foundry.Domain.Catalogue;

/// <summary>
/// The letters and the digits of a name, in lower case: the same whatever separates its words, <c>internal_note</c>,
/// <c>internalNote</c>, <c>Internal note</c>.
/// </summary>
internal static class NameLetters
{
    internal static string Of(string name) => new([.. name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant)]);

    /// <summary>These names but those that read as one of the others.</summary>
    internal static IEnumerable<string> But(IEnumerable<string> names, IEnumerable<string> others)
    {
        var read = others.Select(Of).ToHashSet();
        return names.Where(name => !read.Contains(Of(name)));
    }

    /// <summary>Each place where these letters hold those.</summary>
    internal static IEnumerable<int> PlacesIn(string letters, string held)
    {
        for (var place = letters.IndexOf(held, StringComparison.Ordinal); place >= 0; place = letters.IndexOf(held, place + 1, StringComparison.Ordinal))
        {
            yield return place;
        }
    }
}
