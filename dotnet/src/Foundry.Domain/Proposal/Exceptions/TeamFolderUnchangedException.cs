namespace Foundry.Domain.Proposal;

/// <summary>
/// Refusal of a team folder change that changes nothing (E5.3): names the file; the entry point picks the message.
/// </summary>
public sealed class TeamFolderUnchangedException(DocumentPath path) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TeamFolderUnchanged";

    public DocumentPath Path { get; } = path;
}
