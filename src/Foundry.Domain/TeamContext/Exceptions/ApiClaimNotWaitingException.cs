namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: no claim of this identifier waits for an answer of this person: it was answered or withdrawn, the API received an owner meanwhile, it is of another team space, or it never was (A4.5). The same refusal whichever, so that a claim is never told to exist.</summary>
public sealed class ApiClaimNotWaitingException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiClaimNotWaiting";
}
