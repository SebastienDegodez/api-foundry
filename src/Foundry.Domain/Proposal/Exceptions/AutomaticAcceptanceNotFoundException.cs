namespace Foundry.Domain.Proposal;

/// <summary>
/// Refusal of the cancellation of an automatic acceptance on an item the team rule did not accept, or whose
/// acceptance is already cancelled (E4.3).
/// </summary>
public sealed class AutomaticAcceptanceNotFoundException(ReviewItemKey key) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AutomaticAcceptanceNotFound";

    public ReviewItemKey Key { get; } = key;
}
