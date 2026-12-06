namespace Foundry.Domain.Traffic;

/// <summary>
/// The credentials a recording carries unmasked (§11 Données, E2.17): the names of its credential headers and of its
/// credential query parameters, each sorted; any of them refuses the recording, naming them.
/// </summary>
public sealed class ExposedCredentials(IEnumerable<string> headers, IEnumerable<string> queryParameters)
{
    private readonly SortedSet<string> headers = new(headers, StringComparer.Ordinal);
    private readonly SortedSet<string> queryParameters = new(queryParameters, StringComparer.Ordinal);

    public bool Any => headers.Count > 0 || queryParameters.Count > 0;

    public IReadOnlyList<string> Headers => [.. headers];

    public IReadOnlyList<string> QueryParameters => [.. queryParameters];
}
