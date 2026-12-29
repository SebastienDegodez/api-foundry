namespace Foundry.Domain.Access;

/// <summary>Refusal: no agent this person may change is connected under this identifier. The same for an agent of somebody else as for one that never was.</summary>
public sealed class AgentNotFoundException() : Exception(Reason)
{
    public const string Reason = "AgentNotFound";
}
