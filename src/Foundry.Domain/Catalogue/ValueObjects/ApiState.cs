namespace Foundry.Domain.Catalogue;

/// <summary>
/// The state of an API a person filters the catalogue by (FR-101): « avec écarts », the APIs whose contract / traffic
/// divergences counted hold at least one the team did not accept (FR-102, EP-001-S10).
/// </summary>
public sealed class ApiState
{
    private ApiState()
    {
    }

    /// <summary>« avec écarts »: at least one divergence counted and not accepted.</summary>
    public static ApiState WithDivergences { get; } = new();
}
