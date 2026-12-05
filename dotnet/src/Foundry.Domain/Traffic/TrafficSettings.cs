namespace Foundry.Domain.Traffic;

/// <summary>
/// What a team space sets for the traffic it receives: where the bodies are read (E2.2) and how long the traffic is kept
/// (§11 Données).
/// </summary>
public sealed record TrafficSettings(BodyAttributes Bodies, RetentionPeriod Retention)
{
    /// <summary>OpenTelemetry's body attributes, kept 7 days.</summary>
    public static TrafficSettings Standard() => new(BodyAttributes.Standard(), RetentionPeriod.DefaultPeriod());
}
