namespace Foundry.Application.Shared;

/// <summary>Refusal of a call no agent makes, whatever its person ticked: closed by default (A6.5).</summary>
public sealed class AgentNotAcceptedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AgentNotAccepted";
}
