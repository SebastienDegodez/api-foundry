using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The AI usage journal of an instance that enables no engine, such as the CLI: no call is ever made, so none is kept.
/// </summary>
internal sealed class NoAiUsage : IAiUsageJournalGateway
{
    public bool Record(TeamSpaceId teamSpaceId, AiCalled call) => true;

    public bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader) => true;

    public IReadOnlyList<TeamSpaceId> TeamSpaces() => [];
}
