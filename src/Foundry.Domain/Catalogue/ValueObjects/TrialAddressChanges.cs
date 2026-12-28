using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The values a person changes in the address of the request of an example (P1.5): those of the parameters of its path, by their names, and
/// its whole query string, none when it stays as written. Each value is escaped: it never makes another path, another parameter nor another address.
/// </summary>
public sealed record TrialAddressChanges(IReadOnlyDictionary<string, string> Path, IReadOnlyList<TrialParameter>? Query)
{
    /// <summary>The path of the example with these values in place; refused for a name the operation has not, or a value no segment of a path carries.</summary>
    public string PathOn(OperationKey operation, string written)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(written);
        var places = PathTemplate.AddressOf(operation).Split('/').Select(TrialPathSegment.Of).ToList();
        var segments = written.Split('/');
        foreach (var (name, value) in Path)
        {
            var place = places.FindIndex(segment => segment?.Parameter == name);
            if (place < 0 || segments.Length != places.Count)
            {
                throw new TrialValueRefusedException(name);
            }

            segments[place] = places[place]!.With(value);
        }

        return string.Join('/', segments);
    }

    /// <summary>The query string to send in place of the one the example writes; refused for a parameter neither the example nor the contract names.</summary>
    public string QueryOn(string written, IEnumerable<string> declared)
    {
        ArgumentNullException.ThrowIfNull(written);
        if (Query is null)
        {
            return written;
        }

        var known = declared.Concat(written.Split('&').Select(TrialParameter.NameOf)).ToHashSet(StringComparer.Ordinal);
        return Query.FirstOrDefault(parameter => !known.Contains(parameter.Name)) is { } unknown
            ? throw new TrialValueRefusedException(unknown.Name)
            : string.Join('&', Query.Select(parameter => parameter.Written()));
    }
}
