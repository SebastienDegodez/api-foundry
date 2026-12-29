namespace Foundry.Domain.Access;

/// <summary>A step of an agent and, for a connection alone, what its person ticked: one team space and what it may do there.</summary>
public sealed record AgentAnswer
{
    private AgentAnswer(AgentStep step, TokenScope? scope)
    {
        Step = step;
        Scope = scope;
    }

    public static AgentAnswer Asking { get; } = new(AgentStep.Asking, null);

    public static AgentAnswer Refusal { get; } = new(AgentStep.Refusal, null);

    public static AgentAnswer Disconnection { get; } = new(AgentStep.Disconnection, null);

    public AgentStep Step { get; }

    /// <summary>What the agent may do; none unless it is connected.</summary>
    public TokenScope? Scope { get; }

    /// <summary>The connection with these rights. An agent reviews nothing (A6.8): it is never given more than to propose.</summary>
    public static AgentAnswer Connection(TokenScope scope) => new(AgentStep.Connection, scope.AtMost(TokenAbility.Generation));
}
