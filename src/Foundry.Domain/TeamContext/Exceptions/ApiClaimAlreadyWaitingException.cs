namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: a team space has one claim waiting on an API at most (A4.4).</summary>
public sealed class ApiClaimAlreadyWaitingException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiClaimAlreadyWaiting";
}
