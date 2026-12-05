namespace Foundry.Domain.Proposal;

/// <summary>
/// What an automatic merge came to, beyond its state (E4.3): why it stopped, and the words of the forge or the merge
/// commit; nothing while awaiting.
/// </summary>
public sealed record MergeOutcome(MergeStopCause? Cause, string Words)
{
    internal static readonly MergeOutcome None = new(null, "");

    public string Words { get; } = Words ?? "";
}
