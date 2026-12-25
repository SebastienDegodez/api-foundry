namespace Foundry.Application.Shared;

/// <summary>Refusal of a call no personal token makes, whatever its permission: only what the command line needs is open to them (A6.1).</summary>
public sealed class PersonalTokenNotAcceptedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PersonalTokenNotAccepted";
}
