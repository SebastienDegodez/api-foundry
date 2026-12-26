namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Refusal: the journal of the assignments of the APIs cannot be read (A4.1), so nobody can tell which space an API belongs to.
/// Whatever asks it is refused until an operator repairs the journal: without it, an API transferred would go back to the space of its
/// repository, or be taken for one without owner, whose name every person reads.
/// </summary>
public sealed class ApiAssignmentsUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiAssignmentsUnreadable";
}
