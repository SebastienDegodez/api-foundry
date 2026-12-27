namespace Foundry.Application.TeamSpace;

/// <summary>
/// Refusal: whether another team may validate a claim cannot be read or written (A4.7). An administrator may have disabled it, so only they
/// validate meanwhile.
/// </summary>
public sealed class OtherTeamValidationUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "OtherTeamValidationUnreadable";
}
