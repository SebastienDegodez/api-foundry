namespace Foundry.Domain.ContractScores;

/// <summary>
/// The score of an API and how it came to it: its last score, and its moves, the most recent first. A new score that moves no
/// point replaces the last one and adds no move.
/// </summary>
public sealed record ScoreHistory(KeptScore Last, IReadOnlyList<ScoreMove> Moves)
{
    /// <summary>How many moves are kept: enough to explain the present, in a document that stays small.</summary>
    private const int Kept = 30;

    /// <summary>The history that starts with this score: nothing moved yet.</summary>
    public static ScoreHistory StartedBy(KeptScore first) => new(first, []);

    /// <summary>This history with the next score of the API.</summary>
    public ScoreHistory Then(KeptScore next) =>
        new(next, ScoreMove.Between(Last, next) is { } move ? [move, .. Moves.Take(Kept - 1)] : Moves);
}
