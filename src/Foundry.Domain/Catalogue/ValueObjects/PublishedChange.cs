namespace Foundry.Domain.Catalogue;

/// <summary>A breaking change of a comparison and the review that published its guide (FR-304).</summary>
public sealed record PublishedChange(NamedChange Change, MigrationGuideReview Review)
{
    /// <summary>The day the owner team published the guide (UTC).</summary>
    internal DateOnly PublishedOn() => DateOnly.FromDateTime(Review.Reviewer().At.UtcDateTime);

    /// <summary>What the owner team published.</summary>
    internal PublishedGuide Guide() => Review.Published()!;

    /// <summary>The whole text of what it published, as a partner who may read all of it does.</summary>
    internal PartnerGuideText WholeText() => new(Guide().Explanation.Text, Guide().Calls?.Code);
}

/// <summary>A version proposed or merged, and its breaking changes whose guide the owner team published (FR-609), in the order of its changes.</summary>
public sealed record PublishedVersion(ComparedRelease Compared, IReadOnlyList<PublishedChange> Changes)
{
    /// <summary>What the pass compared.</summary>
    internal VersionComparison Comparison => Compared.Comparison;

    /// <summary>The version in force and the one that breaks it, as a partner reads them.</summary>
    public PartnerRelease Release => PartnerRelease.Of(Compared.Comparison, Compared.ServedUntil);
}

/// <summary>A comparison, and the date until which the version it breaks stays served; none while none is announced (FR-305).</summary>
public sealed record ComparedRelease(VersionComparison Comparison, DateOnly? ServedUntil);
