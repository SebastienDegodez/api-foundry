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
