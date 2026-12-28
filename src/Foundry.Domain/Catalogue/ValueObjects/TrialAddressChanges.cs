using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The values a person changes in the address of the request of an example (P1.5): those of the parameters of its path, by their names, and
/// its whole query string, none when it stays as written. Each value is escaped: it never makes another path, another parameter nor another address.
/// </summary>
public sealed record TrialAddressChanges(IReadOnlyDictionary<string, string> Path, IReadOnlyList<TrialParameter>? Query)
{
    /// <summary>The most characters of a path or of a query string a person changes, once escaped.</summary>
    public const int LongestWritten = 8_000;

    /// <summary>
    /// The path of the example with these values in place; refused for a name the operation has not, a value no segment of a path carries,
    /// or values that would write the path of another of these operations of the API.
    /// </summary>
    public string PathOn(OperationKey operation, string written, IEnumerable<OperationKey> described)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(written);
        if (Path.Count == 0)
        {
            return written;
        }

        var places = PathTemplate.AddressOf(operation).Split('/').Select(TrialPathSegment.Of).ToList();
        var changed = string.Join('/', Path.Aggregate(written.Split('/'), (segments, value) => With(segments, places, value)));
        return changed.Length > LongestWritten || described.Any(other => IsReached(other, operation, written, changed))
            ? throw new TrialValueRefusedException(string.Join(", ", Path.Keys))
            : changed;
    }

    /// <summary>The query string to send in place of the one the example writes; refused for a parameter neither the example nor the contract names, or when it is too long.</summary>
    public string QueryOn(string written, IEnumerable<string> declared)
    {
        ArgumentNullException.ThrowIfNull(written);
        if (Query is null)
        {
            return written;
        }

        var known = declared.Concat(written.Split('&').Select(TrialParameter.NameOf)).Where(name => name.Length > 0).ToHashSet(StringComparer.Ordinal);
        if (Query.FirstOrDefault(parameter => !known.Contains(parameter.Name)) is { } unknown)
        {
            throw new TrialValueRefusedException(unknown.Name);
        }

        var changed = string.Join('&', Query.Select(parameter => parameter.Written()));
        return changed.Length <= LongestWritten ? changed : throw new TrialValueRefusedException(Query.MaxBy(parameter => parameter.Value.Length)!.Name);
    }

    private static string[] With(string[] segments, List<TrialPathSegment?> places, KeyValuePair<string, string> value)
    {
        var place = places.FindIndex(segment => segment?.Parameter == value.Key);
        return place < 0 || segments.Length != places.Count
            ? throw new TrialValueRefusedException(value.Key)
            : [.. segments[..place], places[place]!.With(value.Value), .. segments[(place + 1)..]];
    }

    /// <summary>Whether the changed path is one this other operation of the same verb reads, when the path of the example was not: <c>/methods/default</c> for <c>/methods/{id}</c>.</summary>
    private static bool IsReached(OperationKey other, OperationKey tried, string written, string changed) =>
        PathTemplate.VerbOf(other) == PathTemplate.VerbOf(tried) && IsWritten(other, changed) && !IsWritten(other, written);

    private static bool IsWritten(OperationKey operation, string path)
    {
        var template = PathTemplate.Of(operation);
        var segments = path.Trim('/').Split('/').Select(segment => NameLetters.Of(Uri.UnescapeDataString(segment))).ToList();
        return template.Segments.Count == segments.Count && template.IsWrittenAt(segments, 0);
    }
}
