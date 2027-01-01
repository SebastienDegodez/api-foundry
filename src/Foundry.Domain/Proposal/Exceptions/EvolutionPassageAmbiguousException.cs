namespace Foundry.Domain.Proposal;

/// <summary>An edit names a passage the contract holds more than once: it does not say which one it changes.</summary>
public sealed class EvolutionPassageAmbiguousException(int edit) : Exception(Reason)
{
    public const string Reason = "EvolutionPassageAmbiguous";

    /// <summary>The edit refused, counted from 1.</summary>
    public int Edit { get; } = edit;
}
