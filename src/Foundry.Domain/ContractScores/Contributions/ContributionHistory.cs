namespace Foundry.Domain.ContractScores.Contributions;

/// <summary>
/// What Foundry and Microcks add to an API and how it came to it: what the last pass counted, and its moves, the most recent
/// first. Apart from <see cref="ScoreHistory"/>: neither moves the other.
/// </summary>
public sealed record ContributionHistory(Contribution Last, IReadOnlyList<ContributionMove> Moves)
{
    /// <summary>How many moves are kept: as many as for the score of a contract.</summary>
    private const int Kept = 30;

    /// <summary>The history that starts with this contribution: nothing moved yet.</summary>
    public static ContributionHistory StartedBy(Contribution first) => new(first, []);

    /// <summary>This history once this was counted, at this date: the very same when no need moved.</summary>
    public ContributionHistory Then(Contribution next, DateTimeOffset at)
    {
        var change = ContributionChange.Between(Last, next);
        return change.IsNothing() ? this : new(next, [new ContributionMove(at, change), .. Moves.Take(Kept - 1)]);
    }
}
