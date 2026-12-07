namespace Foundry.Domain.Design;

/// <summary>
/// A body Foundry does not read (E2.9, §11 Données): over <see cref="ObservedObject.Largest"/> characters, or an object
/// that does not close where it should. Its call is counted unread, never failing the list.
/// </summary>
internal sealed class UnreadableBodyException : Exception
{
    // Stryker disable once String : exception message, the call is counted unread and the text read by no behaviour
    internal UnreadableBodyException()
        : base("unreadable body")
    {
    }
}
