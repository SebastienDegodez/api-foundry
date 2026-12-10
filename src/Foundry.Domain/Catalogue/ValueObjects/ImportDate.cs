namespace Foundry.Domain.Catalogue;

/// <summary>
/// When Microcks last imported an API (FR-102): the date its team and its version carry in the catalogue; unknown when
/// Microcks gives none. An unknown date is older than any known one.
/// </summary>
public sealed record ImportDate(DateTimeOffset? At)
{
    /// <summary>Above zero when this import is more recent than the other one, below zero when older, zero on the same date.</summary>
    internal int CompareTo(ImportDate other) => Nullable.Compare(At, other.At);
}
