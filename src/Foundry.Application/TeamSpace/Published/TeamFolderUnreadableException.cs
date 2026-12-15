namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Refusal: a file of the team folder cannot be read (an I/O error, text that is not UTF-8, a link out of the team space).
/// The application cannot name an I/O exception: <c>System.IO</c> is for the adapters.
/// </summary>
public sealed class TeamFolderUnreadableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "TeamFolderUnreadable";

    public TeamFolderUnreadableException()
        : base(Reason)
    {
    }

    public TeamFolderUnreadableException(Exception cause)
        : base(Reason, cause)
    {
    }
}
