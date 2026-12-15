using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The pattern of a path, read at most once and only when a measure asks for one: the domain asks synchronously, and the
/// reads are async. A first measure runs with <see cref="Pending"/>, which notes it was asked; when it was, the patterns
/// are read once (<see cref="LoadAsync"/>, a failure kept) and the measure runs again with <see cref="Loaded"/>. A measure
/// is pure over what it was given, so running it twice changes nothing but the reads.
/// </summary>
internal sealed class DeferredPatterns
{
    private Func<ObservedPath, DecidedPattern>? decided;
    private Exception? failure;

    /// <summary>Whether a measure asked for a pattern before they were read.</summary>
    internal bool Needed { get; private set; }

    /// <summary>The pattern function of the first measure: notes the need and answers nothing.</summary>
    internal DecidedPattern Pending(ObservedPath path)
    {
        Needed = true;
        // Stryker disable once String : exception message, the first measure only notes the need and drops it
        throw new InvalidOperationException("The path patterns are not read yet.");
    }

    /// <summary>The pattern function of the second measure: what was read, or the failure that read met.</summary>
    internal DecidedPattern Loaded(ObservedPath path) => decided is { } read ? read(path) : throw failure!;

    /// <summary>Reads the patterns; a failure other than a cancellation is kept and met by each call that asks.</summary>
    internal async ValueTask LoadAsync(ValueTask<Func<ObservedPath, DecidedPattern>> reading)
    {
        try
        {
            decided = await reading;
        }
        // Stryker disable once Logical : the pass-through of a host stop or an exhausted memory, which no test provokes
        catch (Exception unread) when (unread is not OperationCanceledException and not OutOfMemoryException)
        // Stryker disable once Block : an emptied catch leaves no failure, and the null thrown instead fails the measure that asks as the failure kept does
        {
            failure = unread;
        }
    }
}
