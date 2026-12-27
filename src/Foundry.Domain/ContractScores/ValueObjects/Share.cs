namespace Foundry.Domain.ContractScores;

/// <summary>What a criterion finds in a contract: how many of its subjects meet it, out of how many (14 fields out of 18).</summary>
public sealed record Share(int Met, int Subjects)
{
    /// <summary>How many of these subjects meet the criterion.</summary>
    public static Share Of<T>(IReadOnlyCollection<T> subjects, Func<T, bool> meets) => new(subjects.Count(meets), subjects.Count);

    /// <summary>One subject, the contract itself, that meets the criterion or not.</summary>
    internal static Share Once(bool met) => new(met ? 1 : 0, 1);

    /// <summary>The same share with these other subjects, none of which meets the criterion.</summary>
    internal Share WithUnmet(int others) => this with { Subjects = Subjects + others };

    /// <summary>Whether the contract holds a subject to judge: a criterion without one leaves the total.</summary>
    internal bool HasSubject() => Subjects > 0;

    /// <summary>Whether every subject meets the criterion; so it is without any.</summary>
    internal bool IsWhole() => Met == Subjects;

    /// <summary>Whether half of the subjects at least meet it; so it is without any.</summary>
    internal bool IsHalf() => Met * 2 >= Subjects;

    /// <summary>The part of these points it earns, rounded down.</summary>
    internal Points Of(int possible) => new(possible * Met / Subjects, possible);
}
