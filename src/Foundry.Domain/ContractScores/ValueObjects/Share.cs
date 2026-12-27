namespace Foundry.Domain.ContractScores;

/// <summary>What a criterion finds in a contract: how many of its subjects meet it, out of how many (14 fields out of 18).</summary>
public sealed record Share(int Met, int Subjects)
{
    /// <summary>No subject at all: where a sum of shares starts.</summary>
    internal static Share None { get; } = new(0, 0);

    /// <summary>How many of these subjects meet the criterion.</summary>
    public static Share Of<T>(IReadOnlyCollection<T> subjects, Func<T, bool> meets) => new(subjects.Count(meets), subjects.Count);

    /// <summary>These subjects with those of another share.</summary>
    internal Share With(Share other) => new(Met + other.Met, Subjects + other.Subjects);

    /// <summary>The same share with these other subjects, none of which meets the criterion.</summary>
    internal Share WithUnmet(int others) => this with { Subjects = Subjects + others };

    /// <summary>Whether the contract holds a subject to judge: a criterion without one leaves the total.</summary>
    internal bool HasSubject() => Subjects > 0;

    /// <summary>The part of these points it earns, rounded down.</summary>
    internal Points Of(int possible) => new(possible * Met / Subjects, possible);
}
