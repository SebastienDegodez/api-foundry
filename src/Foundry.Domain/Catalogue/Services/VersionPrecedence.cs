namespace Foundry.Domain.Catalogue;

/// <summary>
/// Which of two imports of one API the catalogue lists, its most recent version (FR-101, FR-102): two versions written as
/// dotted numbers compare as numbers (<see cref="NumberedVersion"/>); otherwise, or when their numbers are equal, the most
/// recent import wins; on the same date, the ordinal text of the version decides.
/// </summary>
public static class VersionPrecedence
{
    /// <summary>The entry ranked first: <paramref name="one"/> when nothing tells them apart.</summary>
    public static CatalogueEntry First(CatalogueEntry one, CatalogueEntry other) => Compare(one, other) >= 0 ? one : other;

    private static int Compare(CatalogueEntry one, CatalogueEntry other)
    {
        var numbered = ByNumbers(NumberedVersion.Of(one.Version()), NumberedVersion.Of(other.Version()));
        if (numbered != 0)
        {
            return numbered;
        }

        var imported = one.Imported().CompareTo(other.Imported());
        return imported != 0 ? imported : string.CompareOrdinal(one.Version().Value, other.Version().Value);
    }

    private static int ByNumbers(NumberedVersion? one, NumberedVersion? other) => one is null || other is null ? 0 : one.CompareTo(other);
}
