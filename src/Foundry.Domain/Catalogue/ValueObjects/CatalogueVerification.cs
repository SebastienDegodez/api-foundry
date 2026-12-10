namespace Foundry.Domain.Catalogue;

/// <summary>
/// The last verification of the catalogue as a person sees it at a moment (NFR-03): the date of the last pass of the
/// projection and the time elapsed since, shown to the whole minute below; none before the first pass, which is never
/// stale.
/// </summary>
public sealed class CatalogueVerification
{
    private readonly DateTimeOffset? at;
    private readonly TimeSpan elapsed;

    private CatalogueVerification(DateTimeOffset? at, TimeSpan elapsed)
    {
        this.at = at;
        this.elapsed = elapsed;
    }

    /// <summary>Before the first pass: no date, no age, never stale.</summary>
    public static CatalogueVerification None { get; } = new(null, TimeSpan.Zero);

    /// <summary>When the last pass ran; none before the first one.</summary>
    public DateTimeOffset? At => at;

    /// <summary>How long ago the last pass ran, to the whole minute below; none before the first one.</summary>
    public TimeSpan? Age => at is null ? null : TimeSpan.FromMinutes(Math.Truncate(elapsed.TotalMinutes));

    /// <summary>
    /// The verification of a pass made at <paramref name="at"/>, seen at <paramref name="now"/>; a pass stamped ahead of
    /// that clock (the clocks of two replicas apart) ran no time ago, never a negative one.
    /// </summary>
    public static CatalogueVerification Of(DateTimeOffset at, DateTimeOffset now) => new(at, TimeSpan.FromTicks(Math.Max(0, (now - at).Ticks)));

    /// <summary>Whether the verification is older than the threshold, strictly; never before the first pass.</summary>
    public bool IsStaleUnder(StalenessThreshold threshold) => at is not null && threshold.IsPassedBy(elapsed);
}
