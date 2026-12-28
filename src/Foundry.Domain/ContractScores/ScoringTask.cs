namespace Foundry.Domain.ContractScores;

/// <summary>
/// The scoring of the last contract of an API, a task kept until it is done: to do as soon as a contract is seen whose score is
/// not kept, done once it is counted, verified once the score kept was read again. It is tried five times in an hour, a restart
/// of Foundry included, then failed until its owner team asks again. Another contract, or a later grid, replaces the task, whatever its state.
/// </summary>
public sealed record ScoringTask(ScoringSubject Subject, ScoringProgress Progress)
{
    /// <summary>The contract to score.</summary>
    public ScoredText Text => Subject.Text;

    /// <summary>
    /// The task of an API whose last contract is this one, given what is kept of it: the very same one when nothing is to change. A
    /// task that was lost, and a score that was, are found again here. A score that is not there right after it was kept spent an
    /// attempt: it would not be there after the next one either.
    /// </summary>
    public static ScoringTask For(ScoredText contract, ScoringTask? known, ScoreHistory? kept, DateTimeOffset now)
    {
        var same = known?.Subject.Covers(contract) is true ? known : null;
        if (kept?.IsUpToDate(contract, now) is true)
        {
            return same is { Progress.State: ScoringState.Verified } ? same : new(ScoringSubject.Of(contract), new(ScoringState.Verified, ScoringAttempts.From(now)));
        }

        return same?.Progress.State switch
        {
            ScoringState.ToDo or ScoringState.Failed => same,
            ScoringState.Done => same.In(ScoringState.ToDo).Missed(same.Progress.Attempts.NextAt),
            _ => ToDo(contract, now),
        };
    }

    /// <summary>Whether an attempt may start.</summary>
    public bool IsDue(DateTimeOffset now) => Progress.State is ScoringState.ToDo && Progress.Attempts.NextAt <= now;

    /// <summary>
    /// This task when an attempt starts, to keep before it does: an attempt that ends the process counts too, and is made again
    /// at once when Foundry starts. Failed when none is left.
    /// </summary>
    public ScoringTask Started() => Progress.Attempts.AreOver() ? In(ScoringState.Failed) : this with { Progress = Progress with { Attempts = Progress.Attempts.WithOneMore() } };

    /// <summary>This task after an attempt that kept the score.</summary>
    public ScoringTask Scored() => In(ScoringState.Done);

    /// <summary>This task after an attempt that failed: to try later, or failed with the last one.</summary>
    public ScoringTask Missed(DateTimeOffset now) => Progress.Attempts.AreOver() ? In(ScoringState.Failed) : this with { Progress = Progress with { Attempts = Progress.Attempts.Later(now) } };

    /// <summary>This task with all its attempts again, when it failed; the very same one otherwise.</summary>
    public ScoringTask Restarted(DateTimeOffset now) => Progress.State is ScoringState.Failed ? ToDo(Text, now) : this;

    private static ScoringTask ToDo(ScoredText contract, DateTimeOffset now) => new(ScoringSubject.Of(contract), new(ScoringState.ToDo, ScoringAttempts.From(now)));

    private ScoringTask In(ScoringState state) => this with { Progress = Progress with { State = state } };
}
