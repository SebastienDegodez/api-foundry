namespace Foundry.Domain.Access;

/// <summary>Refusal: this agent does not wait for this person. The same for an agent of somebody else as for one that never was.</summary>
public sealed class AgentNotWaitingException() : Exception(Reason)
{
    public const string Reason = "AgentNotWaiting";
}
