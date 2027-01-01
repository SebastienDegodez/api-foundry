namespace Foundry.Domain.Proposal;

/// <summary>An edit names a passage the contract does not hold, its comments put aside.</summary>
public sealed class EvolutionPassageNotFoundException(int edit) : Exception(Reason)
{
    public const string Reason = "EvolutionPassageNotFound";

    /// <summary>The edit refused, counted from 1.</summary>
    public int Edit { get; } = edit;
}
