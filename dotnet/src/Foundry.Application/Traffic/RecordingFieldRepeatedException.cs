namespace Foundry.Application.Traffic;

/// <summary>
/// A recording that holds a field a reader reads twice in one object (two <c>headers</c> of one request, two
/// <c>log</c>): no browser exports one, and reading both would let a file pass the bounds of one (E2.17, §11 Innocuité).
/// Its field is one of the names the reader reads, never the file's text.
/// </summary>
public sealed class RecordingFieldRepeatedException(string field) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RecordingFieldRepeated";

    public string Field { get; } = field;
}
