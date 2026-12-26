namespace Foundry.Application.TeamSpace;

/// <summary>
/// Refusal: a claim is made, taken back or answered by a person signed in to the web page whose address is verified (A4.4), never with a
/// personal token, by an agent, a pipeline or a partner.
/// </summary>
public sealed class ClaimNeedsAPersonException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClaimNeedsAPerson";
}
