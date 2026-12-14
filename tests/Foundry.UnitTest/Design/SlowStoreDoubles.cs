using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.AiOutputReuse;

namespace Foundry.UnitTest.Design;

/// <summary>The warnings of the gap filling, by name.</summary>
internal sealed class NamedWarnings : IGapFillingLog
{
    internal List<string> Messages { get; } = [];

    public void SkillLeftOut(TeamSpaceId teamSpaceId, string file, string reason) => Messages.Add(nameof(SkillLeftOut));

    public void CallNotJournaled(TeamSpaceId teamSpaceId) => Messages.Add(nameof(CallNotJournaled));

    public void OutputsNotReadable(TeamSpaceId teamSpaceId, string failure) => Messages.Add(nameof(OutputsNotReadable));

    public void OutputsNotKept(TeamSpaceId teamSpaceId, string failure) => Messages.Add(nameof(OutputsNotKept));
}

/// <summary>A store of AI outputs whose write takes a given time, or never ends, until its token is cancelled.</summary>
internal sealed class SlowOutputs(TimeSpan? delay, TimeProvider? clock = null) : IAiOutputsGateway
{
    private readonly InMemoryAiOutputs inner = new();
    private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Completed once a write is waiting on the clock.</summary>
    internal Task Started => started.Task;

    internal int Updates { get; private set; }

    public ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken) =>
        inner.WrittenAsync(teamSpaceId, provider, api, cancellationToken);

    public async ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken)
    {
        var waiting = Task.Delay(delay ?? Timeout.InfiniteTimeSpan, clock ?? TimeProvider.System, cancellationToken);
        started.TrySetResult();
        await waiting;
        Updates++;
        await inner.UpdateAsync(teamSpaceId, provider, api, change, cancellationToken);
    }
}

/// <summary>A journal whose write takes a given time, or never ends, until its token is cancelled.</summary>
internal sealed class SlowJournal(TimeSpan? delay, TimeProvider? clock = null) : IAiUsageJournalGateway
{
    private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Completed once a write is waiting on the clock.</summary>
    internal Task Started => started.Task;

    public async ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken)
    {
        var waiting = Task.Delay(delay ?? Timeout.InfiniteTimeSpan, clock ?? TimeProvider.System, cancellationToken);
        started.TrySetResult();
        await waiting;
        return true;
    }

    public ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken) =>
        ValueTask.FromResult(true);

    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([]);
}
