namespace Foundry.Domain.Proposal;

/// <summary>Two edits touch the same passage.</summary>
public sealed class EvolutionEditsOverlapException(int former, int next) : Exception(Reason)
{
    public const string Reason = "EvolutionEditsOverlap";

    /// <summary>The two edits, counted from 1, in the order they stand in the contract.</summary>
    public (int Former, int Next) Edits { get; } = (former, next);
}
