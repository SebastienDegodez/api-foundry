using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>What a team space holds, then the decisions that attached and detached its repositories, the most recent first (A2.8).</summary>
public sealed record SpaceRepositoriesViewModel(string Space, IReadOnlyList<SpaceRepositoryViewModel> Repositories, IReadOnlyList<RepositoryDecisionViewModel> Decisions)
{
    internal static SpaceRepositoriesViewModel Of(TeamSpaceId space, SpaceRepositories held) => new(
        space.Value,
        [.. held.HeldBy(space).Select(one => new SpaceRepositoryViewModel(one.Scope.Forge.Identifier, one.Scope.Pattern, one.Configured))],
        [.. held.JournalOf(space).Select(RepositoryDecisionViewModel.Of)]);
}

/// <summary>
/// A repository on its forge, or, for the settings alone, every repository of an owner (<c>acme/*</c>); <paramref name="Configured"/>
/// when the settings of the instance bind it, which take it off alone.
/// </summary>
public sealed record SpaceRepositoryViewModel(string Forge, string Repository, bool Configured);

/// <summary>One decision: who, when, which repository, and whether it attached or detached it.</summary>
public sealed record RepositoryDecisionViewModel(string Person, DateTimeOffset At, string Forge, string Repository, bool Attached)
{
    internal static RepositoryDecisionViewModel Of(RepositoryDecision decision)
    {
        var ((step, (_, repository)), (person, at)) = decision;
        return new(person, at, repository.Forge.Identifier, repository.Value, step == RepositoryStep.Attachment);
    }
}
