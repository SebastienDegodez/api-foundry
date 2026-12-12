namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the « Changements » page of an API (FR-301, NFR-03): its comparisons, the most recent first; whether it
/// is the first version of its name, with nothing to compare, and when Microcks imported it.
/// </summary>
public sealed record ApiChangesViewModel
{
    public ApiChangesViewModel(IEnumerable<VersionComparisonViewModel> comparisons)
    {
        Comparisons = [.. comparisons];
    }

    public IReadOnlyList<VersionComparisonViewModel> Comparisons { get; }

    /// <summary>The API has no comparison and Microcks holds no other version of its name: « première version, rien à comparer ».</summary>
    public bool FirstVersion { get; init; }

    /// <summary>When Microcks imported the version shown; none when Microcks gives no date.</summary>
    public DateTimeOffset? ImportedAt { get; init; }
}
