namespace Foundry.Application.Traffic.Published;

/// <summary>
/// Published language: how long the traffic a team space keeps covers, hence the window of what it observed (E2.10,
/// E2.18, §11 Données): its retention, or less when that traffic is complete only since later; nothing without any.
/// </summary>
public sealed record ObservationWindow(TimeSpan Observed)
{
    /// <summary>Its whole days.</summary>
    public long Days => Observed.Days;

    /// <summary>Its whole hours.</summary>
    public long Hours => Observed.Ticks / TimeSpan.TicksPerHour;
}
