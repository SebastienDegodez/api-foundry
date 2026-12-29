namespace Foundry.Domain.Access;

/// <summary>
/// What a person gave an agent of theirs (A6.5, A6.8): the only team space it is for and whether it reads or also proposes, without an end, and, given apart, what
/// it administers there until a day.
/// </summary>
public sealed record AgentRights(TokenScope Scope, AgentAdministration? Administration)
{
    /// <summary>An agent reviews nothing: it is never given more than to propose, and what it administers is told apart.</summary>
    public TokenScope Scope { get; } = Scope.AtMost(TokenAbility.Generation);

    /// <summary>What is left of these rights at this instant: no administration once its last day is over.</summary>
    public AgentRights At(DateTimeOffset now) => Administration?.IsOverAt(now) is true ? this with { Administration = null } : this;

    /// <summary>Whether the agent has this permission: to administer never comes with another one, nor brings another one.</summary>
    public bool Holds(TokenAbility needed) => needed is TokenAbility.Administration ? Administration is not null : Scope.Holds(needed);
}
