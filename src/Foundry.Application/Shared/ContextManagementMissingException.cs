namespace Foundry.Application.Shared;

/// <summary>
/// Refusal of a change of the settings of a team space (its pull request language, the retention of its traffic, its setup once made) asked by a member
/// who does not administer it: the right « Team context: Manage » is missing (A2.2).
/// </summary>
public sealed class ContextManagementMissingException(string teamSpace) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ContextManagementMissing";

    public string TeamSpace { get; } = teamSpace;
}
