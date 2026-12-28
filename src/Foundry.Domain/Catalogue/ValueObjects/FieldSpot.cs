namespace Foundry.Domain.Catalogue;

/// <summary>
/// Where a field of a contract sits: its place (<c>request</c>, <c>response 201</c> in a proposed contract; <c>body</c>,
/// <c>query</c>, <c>path</c>, <c>header</c>, <c>cookie</c> or <c>response 200</c> in the contract of an API) and its path
/// (<c>customer.email</c>, <c>lines[].sku</c>).
/// </summary>
public sealed record FieldSpot(string Place, string Path)
{
    private const string OfItems = "[].";

    /// <summary>Its own name, the last of its path: <c>email</c> for <c>customer.email</c>, <c>tags[]</c> for the items of <c>tags</c>.</summary>
    internal string Name() => Path[(Path.LastIndexOf('.') + 1)..];

    /// <summary>Whether the other field is this one, or sits under it: a property of it, or of its items.</summary>
    internal bool Holds(FieldSpot other) => Place == other.Place && (Path == other.Path || IsUnder(other.Path));

    /// <summary>
    /// Whether this field, no longer in its place, may now be the other one: in the request still, or in a response still, by the
    /// same path, or by one that ends with it: <c>note</c> of the body, then <c>note</c> of the query or <c>details.note</c>;
    /// <c>[].note</c> of a list, then <c>data[].note</c> once the list is in an object.
    /// </summary>
    internal bool MayHaveMovedTo(FieldSpot other) =>
        (MaskableField.StatusOf(Place) is null) == (MaskableField.StatusOf(other.Place) is null)
        && (EndsWith(other) || other.EndsWith(this));

    /// <summary>Whether its path ends with the other one, whether the body is a list or not.</summary>
    private bool EndsWith(FieldSpot other) => ("." + Path).EndsWith("." + other.InItsBody(), StringComparison.Ordinal);

    private string InItsBody() => Path.StartsWith(OfItems, StringComparison.Ordinal) ? Path[OfItems.Length..] : Path;

    private bool IsUnder(string path) =>
        path.StartsWith(Path + ".", StringComparison.Ordinal) || path.StartsWith(Path + "[]", StringComparison.Ordinal);
}
