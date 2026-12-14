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

    public ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken) => ValueTask.FromResult(true);

    public ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken) => ValueTask.FromResult(true);

    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([]);
}
