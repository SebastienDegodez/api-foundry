using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>The correction log of an instance that keeps none.</summary>
internal sealed class NoCorrectionLog : ICorrectionLog
{
    public void MemoryNotLearned(TeamSpaceId teamSpaceId, string failure)
    {
    }
}
