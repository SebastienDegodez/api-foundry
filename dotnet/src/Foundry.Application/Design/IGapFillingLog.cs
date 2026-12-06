using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: where the AI gap filling says what it left out or could not keep (the Java <c>System.Logger</c> of
/// <c>AiGapFilling</c>). It names a team space, a skill file already made printable and a reason code, never a skill's
/// content nor a value.
/// </summary>
public interface IGapFillingLog
{
    /// <summary>A skill of the team space is left out of the generation: its file and the reason it was refused.</summary>
    void SkillLeftOut(TeamSpaceId teamSpaceId, string file, string reason);

    /// <summary>The AI call could not be journaled: its answer is not used, the design stays without it.</summary>
    void CallNotJournaled(TeamSpaceId teamSpaceId);

    /// <summary>The AI outputs cannot be read, the AI is asked again: the kind of failure.</summary>
    void OutputsNotReadable(TeamSpaceId teamSpaceId, string failure);

    /// <summary>The AI outputs cannot be kept, the next generation asks the AI again: the kind of failure.</summary>
    void OutputsNotKept(TeamSpaceId teamSpaceId, string failure);
}
