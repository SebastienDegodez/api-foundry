using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>Published read model: the transitions a team space declares (E3.5), in file order. Evolution rule: additions only.</summary>
public sealed record TeamTransitions(ValueList<TeamTransitions.TeamTransitionView> Transitions)
{
    /// <summary>One declared transition: the state field (<c>status</c>), the state before (<c>PENDING</c>) and after (<c>CANCELLED</c>).</summary>
    public sealed record TeamTransitionView(string Field, string From, string To);
}
