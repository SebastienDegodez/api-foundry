namespace Foundry.Domain.Access;

/// <summary>What is recorded of an agent.</summary>
public enum AgentStep
{
    /// <summary>It presented itself, and waits for its person.</summary>
    Asking,

    /// <summary>Its person connected it, with what it may do.</summary>
    Connection,

    /// <summary>Its person refused it.</summary>
    Refusal,

    /// <summary>Its person, or an administrator of the instance, disconnected it.</summary>
    Disconnection,
}
