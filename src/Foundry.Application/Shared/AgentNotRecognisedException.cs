namespace Foundry.Application.Shared;

/// <summary>Refusal of a call of API Foundry MCP that does not say which agent makes it: the front that serves it asked Foundry nothing.</summary>
public sealed class AgentNotRecognisedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AgentNotRecognised";
}
