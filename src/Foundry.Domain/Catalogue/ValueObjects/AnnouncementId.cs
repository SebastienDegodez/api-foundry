namespace Foundry.Domain.Catalogue;

/// <summary>
/// The identifier of one announcement of the date until which a version stays served (FR-305), given by the entry point:
/// the journal keeps it once, so that the same announcement sent twice is recorded once.
/// </summary>
public sealed record AnnouncementId(Guid Value)
{
    /// <summary>A new identifier, for an announcement the entry point receives.</summary>
    public static AnnouncementId New() => new(Guid.NewGuid());

    public string Text => Value.ToString("N");
}
