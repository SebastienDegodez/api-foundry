using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>The gap filling log of an instance that keeps none.</summary>
internal sealed class NoGapFillingLog : IGapFillingLog
{
    public void SkillLeftOut(TeamSpaceId teamSpaceId, string file, string reason)
    {
    }

    public void CallNotJournaled(TeamSpaceId teamSpaceId)
    {
    }

    public void OutputsNotReadable(TeamSpaceId teamSpaceId, string failure)
    {
    }

    public void OutputsNotKept(TeamSpaceId teamSpaceId, string failure)
    {
    }
}
