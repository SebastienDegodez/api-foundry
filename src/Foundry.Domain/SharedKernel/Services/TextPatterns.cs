namespace Foundry.Domain.SharedKernel;

/// <summary>The regular expressions the domain writes itself and runs on a team's texts (contracts, configuration files).</summary>
internal static class TextPatterns
{
    /// <summary>
    /// The time one match may take on such a text. The patterns are written to stay linear, so the budget is wide (a large
    /// contract read whole); it only stops an unforeseen catastrophic backtracking from freezing the design.
    /// </summary>
    internal static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(2);
}
