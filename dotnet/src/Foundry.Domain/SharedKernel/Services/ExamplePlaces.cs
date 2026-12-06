using System.Text.RegularExpressions;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The places of a field in an example (<c>request.parameters</c>, <c>request.body</c>, <c>response.body</c>) and its
/// array indexes, the one list both the memory a team learns (TeamContext) and the memory it promoted (Design) read a
/// field path with: <c>response.body[0].customer.id</c> is the field <c>customer.id</c>.
/// </summary>
internal static partial class ExamplePlaces
{
    private static readonly string[] Places = ["request.parameters", "request.body", "response.body"];

    /// <summary>The path without its array indexes (<c>[0]</c>).</summary>
    internal static string WithoutIndexes(string path) => Indexes().Replace(path, string.Empty);

    /// <summary>What follows the place and its dot; none for a path that starts with no place followed by a dot.</summary>
    internal static string? After(string path) =>
        Places.Where(place => path.StartsWith(place + ".", StringComparison.Ordinal)).Select(place => path[(place.Length + 1)..]).FirstOrDefault();

    /// <summary>The path without the place it starts with, if any, the path itself otherwise.</summary>
    internal static string Unplaced(string path) =>
        Places.FirstOrDefault(place => path.StartsWith(place, StringComparison.Ordinal)) is { } place ? path[place.Length..] : path;

    [GeneratedRegex("\\[[0-9]+\\]")]
    private static partial Regex Indexes();
}
