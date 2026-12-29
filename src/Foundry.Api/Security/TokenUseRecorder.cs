using System.Threading.Channels;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Security;

/// <summary>
/// Keeps the last use of the personal tokens (A6.4) and of the agents (A6.10) apart from their calls: a call notes the use once it is answered and never waits for
/// the storage, nor fails with it. A storage slower than the calls loses the oldest uses noted, which the most recent ones replace; one
/// that does not answer is told once, and the next use tries again. What is noted is written before the instance stops.
/// </summary>
internal sealed partial class TokenUseRecorder(RecordTokenUseUseCase record, RecordAgentUseUseCase recordAgent, TimeProvider clock, ILogger<TokenUseRecorder> logger) : BackgroundService
{
    private const int MostWaiting = 1024;

    /// <summary>The time one writing may take: past it the next use goes on. SQLite, which does not hear it, waits up to 30 seconds for another writer.</summary>
    private static readonly TimeSpan LongestWrite = TimeSpan.FromSeconds(5);

    private readonly Channel<NotedUse> noted = Channel.CreateBounded<NotedUse>(new BoundedChannelOptions(MostWaiting) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });
    private readonly Dictionary<string, string> told = [];

    /// <summary>Notes the use of this token once the call is answered, unless the answer refuses it: a token that opens nothing has not served.</summary>
    public void NoteOnceAnswered(HttpContext context, TokenFingerprint token) =>
        NoteOnceServed(context, "a personal token", at => stop => record.HandleAsync(new RecordTokenUseCommand(PassId.New(), new TokenUse(token, at)), stop));

    /// <summary>Notes the activity of this agent in the same way: a call it is refused is none.</summary>
    public void NoteOnceAnswered(HttpContext context, PersonAgent agent) =>
        NoteOnceServed(context, "an agent", at => stop => recordAgent.HandleAsync(new RecordAgentUseCommand(PassId.New(), new AgentUse(agent, at)), stop));

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        noted.Writer.TryComplete();
        if (ExecuteTask is { } writing)
        {
            await Task.WhenAny(writing, Task.Delay(Timeout.Infinite, cancellationToken));
        }

        await base.StopAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var use in noted.Reader.ReadAllAsync(stoppingToken))
        {
            await KeepAsync(use, stoppingToken);
        }
    }

    private void NoteOnceServed(HttpContext context, string whose, Func<DateTimeOffset, Func<CancellationToken, Task>> keptAt) => context.Response.OnCompleted(() =>
    {
        if (context.Response.StatusCode is not (StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden or StatusCodes.Status429TooManyRequests))
        {
            noted.Writer.TryWrite(new NotedUse(whose, keptAt(clock.GetUtcNow())));
        }

        return Task.CompletedTask;
    });

    private async Task KeepAsync(NotedUse use, CancellationToken stopping)
    {
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        bounded.CancelAfter(LongestWrite);
        try
        {
            await use.KeepAsync(bounded.Token);
            told.Remove(use.Whose);
        }
        catch (Exception unkept) when (unkept is not (OutOfMemoryException or AccessViolationException) && !stopping.IsCancellationRequested)
        {
            Tell(use.Whose, Printable.Of(unkept.Message));
        }
    }

    private void Tell(string whose, string reason)
    {
        if (told.GetValueOrDefault(whose) != reason)
        {
            told[whose] = reason;
            LogUnkept(logger, whose, reason);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The last use of {Whose} could not be kept, its page shows the former one: {Reason}")]
    private static partial void LogUnkept(ILogger logger, string whose, string reason);

    /// <summary>A use to keep, and what it is one of: a failure is told once for each.</summary>
    private sealed record NotedUse(string Whose, Func<CancellationToken, Task> KeepAsync);
}
