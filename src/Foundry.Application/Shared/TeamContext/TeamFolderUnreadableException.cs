namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Refusal: a file of the team folder cannot be read (an I/O error, text that is not UTF-8, a link out of the team space).
/// The Java <c>UncheckedIOException</c> of the port, which the application cannot name: <c>System.IO</c> is for the adapters.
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
