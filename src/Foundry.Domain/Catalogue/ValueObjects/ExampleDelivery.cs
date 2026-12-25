namespace Foundry.Domain.Catalogue;

/// <summary>
/// The delivery of an example: when its pull request merged, and whether no other merged pull request ever delivered an example
/// of this name. Otherwise the request Microcks holds may be the one of another delivery, until it imports the last one.
/// </summary>
public sealed record ExampleDelivery(DateTimeOffset At, bool Once)
{
    /// <summary>
    /// Whether what Microcks replayed then is what this delivery brought: the example was delivered once, and tested since its
    /// merge. A test proves nothing of an example delivered again: it may have replayed the former one, not imported again yet.
    /// </summary>
    internal bool IsReplayedBy(ExampleReplay? replay) => Once && replay?.At > At;
}
