namespace Foundry.Application.Shared;

/// <summary>Refusal of a call the person did not tick when they connected the agent: to propose examples (A6.5).</summary>
public sealed class AgentMayNotProposeException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AgentMayNotPropose";
}
