namespace Foundry.Application.Shared;

/// <summary>Refusal of a call that administers, made by an agent whose person did not give it such a right, or gave it until a day that is over (A6.8).</summary>
public sealed class AgentMayNotAdministerException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AgentMayNotAdminister";
}
