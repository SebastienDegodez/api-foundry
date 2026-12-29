namespace Foundry.Domain.Access;

/// <summary>What became of a call of an agent, and the right of the agent it used (A6.11): none when the agent does not have the one it asks, or when it asks none.</summary>
public sealed record AgentResult(TokenAbility? Right, AgentOutcome Outcome)
{
    /// <summary>The result of a call that asks <paramref name="needed"/>, made by an agent that has <paramref name="held"/>.</summary>
    public static AgentResult Of(AgentRights held, TokenAbility? needed, AgentOutcome outcome) =>
        new(needed is { } right && held.Holds(right) ? right : null, outcome);
}
