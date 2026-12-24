namespace Foundry.Application.Access;

/// <summary>
/// Refusal of a decision on the roles or the rights of a team space asked by a member who does not administer it: the right
/// « Members: Manage » is missing (A2.2).
/// </summary>
public sealed class MembersManagementMissingException(string teamSpace) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MembersManagementMissing";

    public string TeamSpace { get; } = teamSpace;
}
