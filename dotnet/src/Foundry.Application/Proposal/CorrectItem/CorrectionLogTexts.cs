using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>The warning of a correction, worded exactly as the Java <c>CorrectItemHandler</c> log line was.</summary>
public static class CorrectionLogTexts
{
    /// <summary>The team memory did not learn a correction.</summary>
    public static string MemoryNotLearned(TeamSpaceId teamSpaceId, string failure)
    {
        return "The team memory of " + teamSpaceId.Value + " did not learn a correction: " + failure;
    }
}
