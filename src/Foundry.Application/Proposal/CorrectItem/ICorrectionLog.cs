using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: where a correction says what went wrong after it was committed and journaled. It names a team space and the
/// kind of failure, never a value.
/// </summary>
public interface ICorrectionLog
{
    /// <summary>The team memory of the team space could not learn a correction: the kind of failure.</summary>
    void MemoryNotLearned(TeamSpaceId teamSpaceId, string failure);
}
