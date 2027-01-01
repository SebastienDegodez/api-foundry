namespace Foundry.Domain.Proposal;

/// <summary>An edit replaces a passage by itself.</summary>
public sealed class EvolutionChangesNothingException(int edit) : Exception(Reason)
{
    public const string Reason = "EvolutionChangesNothing";

    /// <summary>The edit refused, counted from 1.</summary>
    public int Edit { get; } = edit;
}
