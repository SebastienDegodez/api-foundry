namespace Foundry.Application.Traffic;

/// <summary>
/// A HAR file past one of the bounds its reader keeps (E2.17, §11 Innocuité): more entries than it reads, a value longer
/// than it reads, or more tokens than it walks. Refused whole, never read past its bound.
/// </summary>
public sealed class RecordingTooLargeException(RecordingBound bound, long limit) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RecordingTooLarge";

    /// <summary>Which bound the file passed.</summary>
    public RecordingBound Bound { get; } = bound;

    public long Limit { get; } = limit;
}

/// <summary>The bounds a HAR reader keeps (Java <c>RecordingTooLarge.Bound</c>).</summary>
public enum RecordingBound
{
    Entries,
    ValueCharacters,
    Tokens,
}
