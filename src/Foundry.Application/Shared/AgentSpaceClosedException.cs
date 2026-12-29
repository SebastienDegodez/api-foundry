namespace Foundry.Application.Shared;

/// <summary>Refusal of any call of an agent whose person has no role left in the team space they connected it for (A6.5).</summary>
public sealed class AgentSpaceClosedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AgentSpaceClosed";
}
