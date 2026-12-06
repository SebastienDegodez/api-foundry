namespace Foundry.Application.Design;

/// <summary>
/// The decisions a team space's divergence journal keeps at most (E2.10, §11 Audit), <see cref="Standard"/> unless the host
/// is set otherwise (<c>foundry.divergences.most-decisions</c>): the decision past it is refused
/// (<see cref="DivergenceDecisionsFullException"/>), and the journal is read up to it, never further.
/// </summary>
public sealed record DivergenceDecisionsBound
{
    /// <summary>The bound of a host that sets none.</summary>
    public const int Standard = 10_000;

    public DivergenceDecisionsBound(int most)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(most, 1);
        Most = most;
    }

    /// <summary>The decisions a journal keeps at most, one or more.</summary>
    public int Most { get; }

    /// <summary>The bound of a host that sets none: <see cref="Standard"/>.</summary>
    public static DivergenceDecisionsBound Default => new(Standard);
}
