namespace Foundry.Domain.Design;

/// <summary>
/// Where a field was observed: its place (<c>query</c>, <c>request</c>, <c>response 201</c>) and its path in the
/// body (<c>customer.email</c>, <c>lines[].sku</c>; empty for the body itself).
/// </summary>
public sealed record SchemaPath(string Place, string Path)
{
    private const string Dot = ".";
    private const string ItemsMark = "[]";
    private const string EntriesMark = "*";

    internal SchemaPath Property(string name) => new(Place, Path.Length == 0 ? name : Path + Dot + name);

    /// <summary>The entries of a map keyed by values, written <c>*</c>.</summary>
    internal SchemaPath Entries() => Property(EntriesMark);

    /// <summary>Whether it stands for the entries of a map: any number of them, none required.</summary>
    public bool NamesEntries() => Path == EntriesMark || Path.EndsWith(Dot + EntriesMark, StringComparison.Ordinal);

    internal SchemaPath Items() => new(Place, Path + ItemsMark);
}
