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

    /// <summary>Whether it is an Events API: its operations are the sides of its channels, and its changes those of its messages.</summary>
    public bool Events { get; init; }

    /// <summary>Whether it is a GraphQL API: its operations are its queries, its mutations, its subscriptions and the types they use.</summary>
    public bool GraphQl { get; init; }

    /// <summary>Whether it is a gRPC service, whose versions Foundry does not compare yet: it has no comparison, and nobody can tell that nothing changed.</summary>
    public bool Grpc { get; init; }

    /// <summary>The API has no comparison and Microcks holds no other version of its name: « première version, rien à comparer ».</summary>
    public bool FirstVersion { get; init; }

    /// <summary>When Microcks imported the version shown; none when Microcks gives no date.</summary>
    public DateTimeOffset? ImportedAt { get; init; }

    /// <summary>
    /// Since which version <see cref="Comparisons"/> are, when a reader asked for one: they are then what came into force since, the
    /// oldest first; none for the whole page.
    /// </summary>
    public ChangesSinceViewModel? Since { get; init; }

    /// <summary>When the last pass of the projection verified the page; none before the first one (NFR-03).</summary>
    public DateTimeOffset? VerifiedAt { get; init; }

    /// <summary>Whether that verification is older than the staleness threshold of the instance, strictly (NFR-03).</summary>
    public bool Stale { get; init; }
}
