namespace Foundry.Domain.Traffic;

/// <summary>
/// The headers of a request or a response by lower-case name, in name order, as the span recorded them
/// (<c>http.request.header.content-type</c>) (E2.7).
/// </summary>
public sealed class Headers : IEquatable<Headers>
{
    private readonly SortedDictionary<string, string> headers;

    public Headers(IEnumerable<KeyValuePair<string, string>> headers)
    {
        this.headers = new SortedDictionary<string, string>(headers.ToDictionary(StringComparer.Ordinal), StringComparer.Ordinal);
    }

    /// <summary>The headers, in name order.</summary>
    public IReadOnlyDictionary<string, string> Values => headers;

    /// <summary>The value of the header of that lower-case name, none when the span recorded none.</summary>
    internal string? Value(string name) => headers.GetValueOrDefault(name);

    /// <summary>The names of its credential headers whose value is not masked (§11 Données, E2.17).</summary>
    internal IEnumerable<string> ExposedCredentials() =>
        headers.Where(header => CredentialHeader.Exposes(header.Key, header.Value)).Select(header => header.Key);

    /// <summary>The same headers but those carrying a credential (§11 Données).</summary>
    internal Headers WithoutCredentials() => new(headers.Where(header => !CredentialHeader.Carries(header.Key)));

    public bool Equals(Headers? other) => other is not null && headers.SequenceEqual(other.headers);

    public override bool Equals(object? obj) => Equals(obj as Headers);

    public override int GetHashCode() => headers.Aggregate(0, (hash, header) => HashCode.Combine(hash, header.Key, header.Value));
}
