namespace Foundry.Application.Access;

/// <summary>
/// Refusal: the requests to join the team spaces, or the roles that close them, cannot be read (A2.10). None is made nor answered meanwhile;
/// the roles are still given directly.
/// </summary>
public sealed class JoinRequestsUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "JoinRequestsUnreadable";
}
