using System.Threading.Channels;
using Foundry.Application.Shared;

namespace Foundry.Api.Security;

/// <summary>
/// What is noted of the calls and kept apart from them: a call never waits for the storage, nor fails with it. A storage slower than the calls loses
/// notes, the oldest or the newest as each kind chooses; one that does not answer is told once for each kind of note, and the next note tries again. What is noted is written before
/// the instance stops.
/// </summary>
internal abstract class NotesKeptApart : BackgroundService
{
    private const int MostWaiting = 1024;

    /// <summary>The time one writing may take: past it the next note goes on. SQLite, which does not hear it, waits up to 30 seconds for another writer.</summary>
    private static readonly TimeSpan LongestWrite = TimeSpan.FromSeconds(5);

    private readonly Channel<Note> noted;
    private readonly Dictionary<string, string> told = [];

    /// <param name="whenFull">Which note is lost when too many wait: the oldest, or, for <see cref="BoundedChannelFullMode.Wait"/>, the one <see cref="Keep"/> then refuses.</param>
    protected NotesKeptApart(BoundedChannelFullMode whenFull) => noted = Channel.CreateBounded<Note>(
        new BoundedChannelOptions(MostWaiting) { FullMode = whenFull, SingleReader = true });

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
        await foreach (var note in noted.Reader.ReadAllAsync(stoppingToken))
        {
            await KeepAsync(note, stoppingToken);
        }
    }

    /// <summary>Has this kept by the worker, about a call of <paramref name="whose"/>; false when it is not taken.</summary>
    protected bool Keep(string whose, Func<CancellationToken, Task> keepAsync) => noted.Writer.TryWrite(new Note(whose, keepAsync));

    /// <summary>Tells the operator that a note could not be kept, and why.</summary>
    protected abstract void TellUnkept(string whose, string reason);

    /// <summary>Whether the answer refuses the call: who calls may not do it, or calls too often.</summary>
    protected static bool IsRefused(int status) => status is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden or StatusCodes.Status429TooManyRequests;

    private async Task KeepAsync(Note note, CancellationToken stopping)
    {
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        bounded.CancelAfter(LongestWrite);
        try
        {
            await note.KeepAsync(bounded.Token);
            told.Remove(note.Whose);
        }
        catch (Exception unkept) when (unkept is not (OutOfMemoryException or AccessViolationException) && !stopping.IsCancellationRequested)
        {
            Tell(note.Whose, Printable.Of(unkept.Message));
        }
    }

    private void Tell(string whose, string reason)
    {
        if (told.GetValueOrDefault(whose) != reason)
        {
            told[whose] = reason;
            TellUnkept(whose, reason);
        }
    }

    /// <summary>What to keep, and whose call it is about.</summary>
    private sealed record Note(string Whose, Func<CancellationToken, Task> KeepAsync);
}
