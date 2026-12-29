namespace Foundry.Domain.Access;

/// <summary>A step of an agent and, for a connection alone, what its person gave it.</summary>
public sealed record AgentAnswer
{
    private AgentAnswer(AgentStep step, AgentRights? rights)
    {
        Step = step;
        Rights = rights;
    }

    public static AgentAnswer Asking { get; } = new(AgentStep.Asking, null);

    public static AgentAnswer Refusal { get; } = new(AgentStep.Refusal, null);

    public static AgentAnswer Disconnection { get; } = new(AgentStep.Disconnection, null);

    public AgentStep Step { get; }

    /// <summary>What the agent may do; none unless it is connected.</summary>
    public AgentRights? Rights { get; }

    /// <summary>The connection with these rights.</summary>
    public static AgentAnswer Connection(AgentRights rights) => new(AgentStep.Connection, rights);
}
