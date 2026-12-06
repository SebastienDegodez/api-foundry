namespace Foundry.Application.Design;

/// <summary>
/// Why the AI was called (E1.7, §11 Audit): gaps no written output answers yet (a first generation, or an operation
/// changed since), or a regeneration a person asked for.
/// </summary>
public enum AiCallReason
{
    UnwrittenGaps,
    RequestedRegeneration,
}

/// <summary>The text of an <see cref="AiCallReason"/> as the journal writes it.</summary>
public static class AiCallReasonExtensions
{
    private const string RequestedRegenerationText = "requested-regeneration";

    /// <summary>The reason as the journal writes it.</summary>
    public static string Text(this AiCallReason reason) =>
        reason == AiCallReason.RequestedRegeneration ? RequestedRegenerationText : "unwritten-gaps";

    /// <summary>The reason the journal wrote; any other text, or none, is a call about unwritten gaps.</summary>
    public static AiCallReason WithText(string? text) =>
        text == RequestedRegenerationText ? AiCallReason.RequestedRegeneration : AiCallReason.UnwrittenGaps;
}
