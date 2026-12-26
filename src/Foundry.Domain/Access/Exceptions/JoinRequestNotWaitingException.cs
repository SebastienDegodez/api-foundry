namespace Foundry.Domain.Access;

/// <summary>Refusal: no request of this identifier waits for an answer of this person: it was answered or withdrawn, a role was given meanwhile, it is about a space they do not administer, or it never was. The same refusal whichever, so that a request is never told to exist (A2.11).</summary>
public sealed class JoinRequestNotWaitingException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "JoinRequestNotWaiting";
}
