using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>The decisions of the administrators on the repositories of the team spaces (A2.8), in the order they were recorded.</summary>
public sealed class RepositoryDecisions
{
    private readonly ValueList<RepositoryDecision> decisions;

    public RepositoryDecisions(IEnumerable<RepositoryDecision> decisions)
    {
        this.decisions = new ValueList<RepositoryDecision>(decisions);
    }

    /// <summary>No decision yet.</summary>
    public static RepositoryDecisions None { get; } = new([]);

    /// <summary>What is attached now: each repository of a space whose last decision attached it.</summary>
    internal IReadOnlyList<SpaceRepository> InForce =>
        [.. decisions
            .GroupBy(decision => (decision.Change.Subject.Space, decision.Change.Subject.Repository.Forge, decision.Change.Subject.Repository.Compared))
            .Select(about => about.Last().Change)
            .Where(change => change.Step == RepositoryStep.Attachment)
            .Select(change => change.Subject)];

    /// <summary>What was ever attached, still or no more.</summary>
    internal IEnumerable<SpaceRepository> EverAttached => decisions.Select(decision => decision.Change.Subject);

    /// <summary>How many decisions there are.</summary>
    internal int Count => decisions.Count;

    /// <summary>Whether one of these repositories was attached or detached after the first <paramref name="since"/> decisions.</summary>
    internal bool Decided(IReadOnlyCollection<RepositoryName> repositories, int since) =>
        decisions.Skip(since).Any(decision => repositories.Any(decision.Change.Subject.Repository.IsThatOf));

    /// <summary>The decisions about this team space, the most recent first.</summary>
    internal IReadOnlyList<RepositoryDecision> Of(TeamSpaceId space) => [.. decisions.Where(decision => decision.Change.Subject.Space == space).Reverse()];
}
