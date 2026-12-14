using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the journal of the AI calls, one per team space (§11 Audit, §11 Isolation): every call is kept with its input,
/// skill, score and model version.
/// </summary>
public interface IAiUsageJournalGateway : IKeptAiUsageGateway
{
    /// <summary>
    /// Keeps this call in the team space's journal; false when it cannot be kept, and the call's answer is then not used
    /// (no AI call without its trace).
    /// </summary>
    ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken);
}
