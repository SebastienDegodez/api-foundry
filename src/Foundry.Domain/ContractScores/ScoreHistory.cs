using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;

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

    /// <summary>
    /// The history of an API whose last contract is this one; the very same one when nothing changed. The contract is read further, by
    /// <paramref name="contents"/>, only when something is left to count for it. One that cannot be read (none) leaves the last score and
    /// its date. A grace that is over ends even then.
    /// </summary>
    public static ScoreHistory? After(ScoreHistory? kept, ScoredText contract, Func<ContractToScore?> contents, DateTimeOffset now)
    {
        var history = kept?.At(now);
        if (history?.IsUpToDate(contract, now) is true || contents() is not { } read)
        {
            return history;
        }

        return history?.Next(contract, read, now) ?? StartedBy(KeptScore.Of(contract, read, now));
    }

    /// <summary>
    /// Whether nothing is left to count for this contract: its last score is the one of this text, by the grid in force, with no
    /// grace that is over; or a later grid made it of this text.
    /// </summary>
    public bool IsUpToDate(ScoredText contract, DateTimeOffset now) =>
        IsOfALaterGrid() ? Last.Origin.Text == contract : Last.Holds(contract) && ReferenceEquals(At(now), this);

    /// <summary>Whether a later grid made the last score: what follows it is another replica's to count, while the instance is updated.</summary>
    public bool IsOfALaterGrid() => Last.Origin.Scoring.GridVersion > ScoringGrid.Version;

    /// <summary>
    /// This history once its contract, the card of its agent or the grid changed. When several did, the contract is scored by the former
    /// grid first, beside the former card, then beside the new one, so that each move has one cause: what the contract or the card lost is
    /// lost at once, what the grid takes waits for the end of a grace.
    /// A former grid that can no longer be replayed leaves one move, because of the grid: the contract is not blamed for it.
    /// </summary>
    public ScoreHistory Next(ScoredText text, ContractToScore contract, DateTimeOffset at)
    {
        var former = Last.Origin.Scoring.GridVersion;
        var history = ScoringGrid.Replays(former) ? ByText(text.Beside(Last.Origin.Text.Card), contract, at).ByText(text, contract, at) : this;
        return former == ScoringGrid.Version ? history : history.ByGrid(KeptScore.Of(text, contract, at));
    }

    /// <summary>This history at this date: the very same, unless a grace is over, whose status then falls because of the grid.</summary>
    public ScoreHistory At(DateTimeOffset now)
    {
        var score = Last.Appraisal.Score.At(now);
        return score == Last.Appraisal.Score ? this : Then(Last.With(score, now));
    }

    /// <summary>This history once this text is scored by the same grid; the very same one when it already is.</summary>
    private ScoreHistory ByText(ScoredText text, ContractToScore contract, DateTimeOffset at) =>
        text == Last.Origin.Text ? this : ByContract(KeptScore.Of(text, contract, new Scoring(Last.Origin.Scoring.GridVersion, at)));

    private ScoreHistory ByContract(KeptScore next) => Then(next.With(next.Appraisal.Score.After(Last.Appraisal.Score), next.Origin.Scoring.At));

    private ScoreHistory ByGrid(KeptScore next) => Then(next.With(next.Appraisal.Score.ByAnotherGrid(Last.Appraisal.Score, next.Origin.Scoring.At), next.Origin.Scoring.At));

    /// <summary>This history with the next score of the API.</summary>
    internal ScoreHistory Then(KeptScore next) =>
        new(next, ScoreMove.Between(Last, next) is { } move ? [move, .. Moves.Take(Kept - 1)] : Moves);
}
