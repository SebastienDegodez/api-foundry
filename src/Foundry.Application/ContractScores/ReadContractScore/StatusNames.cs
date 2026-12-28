using Foundry.Domain.ContractScores;

namespace Foundry.Application.ContractScores;

/// <summary>The codes of the statuses, as every reader of the points receives them: what an agent may do of the API, and how ready it is for a person.</summary>
internal static class StatusNames
{
    /// <summary>The four of the scale of the agents; a score reaches here on it, whatever it was kept with.</summary>
    internal static string OfAgents(ReadinessLevel level) => level switch
    {
        ReadinessLevel.NotReady => "human-only",
        ReadinessLevel.Basic => "machine-readable",
        ReadinessLevel.Ready => "agent-ready",
        ReadinessLevel.Best => "agent-native",
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
    };

    internal static string OfHumans(ReadinessLevel level) => level switch
    {
        ReadinessLevel.NotReady => "not-ready",
        ReadinessLevel.Basic => "basic",
        ReadinessLevel.AlmostReady => "almost-ready",
        ReadinessLevel.Ready => "ready",
        ReadinessLevel.Best => "exemplary",
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
    };
}
