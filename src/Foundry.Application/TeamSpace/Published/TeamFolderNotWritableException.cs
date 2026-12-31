namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Refusal: the team folder cannot be written (a folder Foundry may only read, a full disk): nothing was written.
/// The application cannot name an I/O exception: <c>System.IO</c> is for the adapters.
/// </summary>
public sealed class TeamFolderNotWritableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "TeamFolderNotWritable";
}
