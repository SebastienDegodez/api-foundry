namespace Foundry.Domain.Access;

/// <summary>Refusal: a person has one request waiting for a team space at most (A2.10).</summary>
public sealed class JoinRequestAlreadyWaitingException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "JoinRequestAlreadyWaiting";
}
