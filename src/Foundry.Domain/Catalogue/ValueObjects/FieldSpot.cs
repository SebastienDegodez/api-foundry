namespace Foundry.Domain.Catalogue;

/// <summary>
/// Where a field of a contract sits: its place (<c>request</c>, <c>response 201</c> in a proposed contract; <c>body</c>,
/// <c>query</c>, <c>path</c>, <c>header</c>, <c>cookie</c> or <c>response 200</c> in the contract of an API) and its path
/// (<c>customer.email</c>, <c>lines[].sku</c>).
/// </summary>
public sealed record FieldSpot(string Place, string Path)
{
    /// <summary>Its own name, the last of its path: <c>email</c> for <c>customer.email</c>, <c>tags</c> for <c>tags[]</c>.</summary>
    internal string Name() => Path[(Path.LastIndexOf('.') + 1)..].Replace("[]", string.Empty, StringComparison.Ordinal);

    /// <summary>Whether the other field is this one, or sits under it: a property of it, or of its items.</summary>
    internal bool Holds(FieldSpot other) => Place == other.Place && (Path == other.Path || IsUnder(other.Path));

    private bool IsUnder(string path) =>
        path.StartsWith(Path + ".", StringComparison.Ordinal) || path.StartsWith(Path + "[]", StringComparison.Ordinal);
}
