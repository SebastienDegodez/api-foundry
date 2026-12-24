namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the « Calendrier » panel of the « Changements » page of an API (FR-305, NFR-03): the owner team the
/// caller manages the API for, who may fix the date (none for anyone else), the new version and since when it is available on the mock,
/// and the date until which the old version stays served; none of either while the API has no comparison.
/// </summary>
public sealed record ApiCalendarViewModel(string? Team, NewVersionViewModel? NewVersion, OldVersionViewModel? OldVersion)
{
    /// <summary>The owner team the caller belongs to without the right « API: Manage »; none when they have it, or belong to no owner team.</summary>
    public string? MissingRightIn { get; init; }

    /// <summary>When the last pass of the projection verified the panel; none before the first one (NFR-03).</summary>
    public DateTimeOffset? VerifiedAt { get; init; }

    /// <summary>Whether that verification is older than the staleness threshold of the instance, strictly (NFR-03).</summary>
    public bool Stale { get; init; }
}

/// <summary>The new version, the one the most recent comparison proposes, and since when the portal saw it on the mock; none while Microcks does not hold it.</summary>
public sealed record NewVersionViewModel(string Version, DateTimeOffset? AvailableSince);

/// <summary>
/// The old version, the version in force of the most recent comparison, and the date until which it stays served, with the
/// team that fixed it and when; none of these while no date was announced.
/// </summary>
public sealed record OldVersionViewModel(string Version, DateOnly? ServedUntil, string? ChangedBy, DateTimeOffset? ChangedAt);
