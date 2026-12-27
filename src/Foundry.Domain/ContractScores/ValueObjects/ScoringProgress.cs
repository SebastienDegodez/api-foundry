namespace Foundry.Domain.ContractScores;

/// <summary>Where the scoring of a contract stands.</summary>
public enum ScoringState
{
    /// <summary>The contract was seen, its score is still to count.</summary>
    ToDo,

    /// <summary>The score was counted and kept.</summary>
    Done,

    /// <summary>The score kept was read again, and is the one of the last contract.</summary>
    Verified,

    /// <summary>Every attempt failed: the owner team may ask for more.</summary>
    Failed,
}

/// <summary>The attempts at a scoring: how many were made, and when the next one may start.</summary>
public sealed record ScoringAttempts(int Made, DateTimeOffset NextAt)
{
    /// <summary>What is waited after each failed attempt but the last: five attempts in an hour.</summary>
    private static readonly TimeSpan[] Waits = [TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(30)];

    /// <summary>None made, the first one now.</summary>
    internal static ScoringAttempts From(DateTimeOffset now) => new(0, now);

    /// <summary>Whether none is left.</summary>
    internal bool AreOver() => Made > Waits.Length;

    internal ScoringAttempts WithOneMore() => this with { Made = Made + 1 };

    /// <summary>These attempts after one that failed: the next one waits longer each time.</summary>
    internal ScoringAttempts Later(DateTimeOffset now) => this with { NextAt = now + Waits[Made - 1] };
}

/// <summary>Where a scoring stands, and its attempts.</summary>
public sealed record ScoringProgress(ScoringState State, ScoringAttempts Attempts);
