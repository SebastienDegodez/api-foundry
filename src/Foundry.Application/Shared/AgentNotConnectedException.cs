namespace Foundry.Application.Shared;

/// <summary>Refusal of a call of an agent its person has not connected, or made with the identity of another person (A6.5): nothing tells which.</summary>
public sealed class AgentNotConnectedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AgentNotConnected";
}
