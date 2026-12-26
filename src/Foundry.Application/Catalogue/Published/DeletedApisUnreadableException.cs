namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Refusal: the journal of the deletions of the APIs cannot be read (A2.9), so nobody can tell which API is deleted. Whatever asks it is
/// refused until an operator repairs the journal: without it, a deleted API would be shown again.
/// </summary>
public sealed class DeletedApisUnreadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "DeletedApisUnreadable";
}
