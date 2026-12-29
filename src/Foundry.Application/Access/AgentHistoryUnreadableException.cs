namespace Foundry.Application.Access;

/// <summary>Refusal: what an agent did cannot be read (A6.11). It changes nothing of what the agents may do.</summary>
public sealed class AgentHistoryUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AgentHistoryUnreadable";
}
