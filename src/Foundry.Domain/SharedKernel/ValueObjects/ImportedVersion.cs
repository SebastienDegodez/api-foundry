namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A version of an API as Microcks imported it, with the date of that import, unknown when Microcks gives none. The most recent version
/// of a name is the one the catalogue lists (FR-101) and the one that tells the owner of the API (A4.2). Shared kernel: both ask it here.
/// </summary>
public sealed record ImportedVersion(ApiVersion Version, DateTimeOffset? At)
{
    /// <summary>
    /// The most recent last: two versions written as dotted numbers compare as numbers (<see cref="NumberedVersion"/>); otherwise, or
    /// when their numbers are equal, by the date of their import, an unknown one before any other; then by the ordinal text of the version.
    /// </summary>
    public static IComparer<ImportedVersion> Precedence { get; } = Comparer<ImportedVersion>.Create((one, other) => one.CompareTo(other));

    private int CompareTo(ImportedVersion other)
    {
        var numbered = NumberedVersion.Of(Version) is { } number && NumberedVersion.Of(other.Version) is { } otherNumber ? number.CompareTo(otherNumber) : 0;
        if (numbered != 0)
        {
            return numbered;
        }

        var imported = Nullable.Compare(At, other.At);
        return imported != 0 ? imported : string.CompareOrdinal(Version.Value, other.Version.Value);
    }
}
