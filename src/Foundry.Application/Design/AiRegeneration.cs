using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Whether a person asks the AI again for a generation (E1.7, 2nd sentence): the AI outputs already written are taken
/// again unless a person asks for new ones.
/// </summary>
public enum AiRegeneration
{
    /// <summary>The outputs already written are taken again; only what changed is asked.</summary>
    NotRequested,

    /// <summary>Every gap is asked again and its answer replaces the written one.</summary>
    Requested,
}

/// <summary>What asking the AI again changes for a generation.</summary>
public static class AiRegenerationExtensions
{
    /// <summary>The gaps to ask: every gap when a person asked again, otherwise only those no written output answers.</summary>
    public static IReadOnlyList<ValueField> Asked(this AiRegeneration regeneration, IReadOnlyList<ValueField> gaps, WrittenAiOutputs written, AskedWith askedWith) =>
        regeneration == AiRegeneration.Requested ? gaps : written.Unwritten(gaps, askedWith);

    /// <summary>Why the AI is called: a requested regeneration, or gaps no written output answers.</summary>
    public static AiCallReason Reason(this AiRegeneration regeneration) =>
        regeneration == AiRegeneration.Requested ? AiCallReason.RequestedRegeneration : AiCallReason.UnwrittenGaps;
}
