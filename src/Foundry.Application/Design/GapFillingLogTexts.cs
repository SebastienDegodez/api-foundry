using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>The warnings of the AI gap filling, worded exactly as the Java <c>AiGapFilling</c> log lines were.</summary>
public static class GapFillingLogTexts
{
    /// <summary>A skill of the team space is left out of the generation.</summary>
    public static string SkillLeftOut(TeamSpaceId teamSpaceId, string file, string reason)
    {
        return "A skill of " + teamSpaceId.Value + " is left out of the generation: " + file + " (" + reason + ")";
    }

    /// <summary>The AI call could not be journaled.</summary>
    public static string CallNotJournaled(TeamSpaceId teamSpaceId)
    {
        return "The AI call of " + teamSpaceId.Value + " could not be journaled: its answer is not used, the design stays without it";
    }

    /// <summary>The AI outputs cannot be read.</summary>
    public static string OutputsNotReadable(TeamSpaceId teamSpaceId, string failure)
    {
        return "The AI outputs of " + teamSpaceId.Value + " cannot be read, the AI is asked again: " + failure;
    }

    /// <summary>The AI outputs cannot be kept.</summary>
    public static string OutputsNotKept(TeamSpaceId teamSpaceId, string failure)
    {
        return "The AI outputs of " + teamSpaceId.Value + " cannot be kept, the next generation asks the AI again: " + failure;
    }
}
