namespace Foundry.Application.Access;

/// <summary>Refusal: what the agents may do cannot be read (A6.5). No agent does anything meanwhile, and none is connected.</summary>
public sealed class AgentConnectionsUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AgentConnectionsUnreadable";
}
