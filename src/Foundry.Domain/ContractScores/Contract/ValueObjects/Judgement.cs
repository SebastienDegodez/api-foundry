namespace Foundry.Domain.ContractScores.Contract;

/// <summary>What a criterion finds in a contract: the share that meets it, and where the others are.</summary>
public sealed record Judgement(Share Share, IReadOnlyList<ContractPlace> Unmet)
{
    /// <summary>How many of these subjects meet the criterion, and the places of those that do not.</summary>
    internal static Judgement Of<T>(IReadOnlyCollection<T> subjects, Func<T, bool> meets)
        where T : IPlaced
    {
        List<ContractPlace> unmet = [.. subjects.Where(subject => !meets(subject)).Select(subject => subject.Place)];
        return new Judgement(new Share(subjects.Count - unmet.Count, subjects.Count), unmet);
    }

    /// <summary>The same for subjects every contract must hold: without any, the contract itself lacks them.</summary>
    internal static Judgement OfDeclared<T>(IReadOnlyCollection<T> subjects, Func<T, bool> meets)
        where T : IPlaced => subjects.Count == 0 ? Once(false) : Of(subjects, meets);

    /// <summary>One subject, the contract itself, that meets the criterion or not: its place says nothing more.</summary>
    internal static Judgement Once(bool met) => new(new Share(met ? 1 : 0, 1), []);

    /// <summary>No subject to judge.</summary>
    internal static Judgement Nothing { get; } = new(new Share(0, 0), []);

    /// <summary>The same judgement with these other subjects, none of which meets the criterion.</summary>
    internal Judgement WithUnmet(IReadOnlyList<ContractPlace> others) =>
        new(Share with { Subjects = Share.Subjects + others.Count }, [.. Unmet, .. others]);

    /// <summary>Whether something is left to do.</summary>
    internal bool LacksSomething() => !Share.IsWhole();
}
