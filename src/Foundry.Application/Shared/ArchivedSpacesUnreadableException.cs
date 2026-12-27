namespace Foundry.Application.Shared;

/// <summary>Refusal: the journal of the archived team spaces cannot be read (A2.2): Foundry no longer knows which spaces are open, so it opens none.</summary>
public sealed class ArchivedSpacesUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ArchivedSpacesUnreadable";
}
