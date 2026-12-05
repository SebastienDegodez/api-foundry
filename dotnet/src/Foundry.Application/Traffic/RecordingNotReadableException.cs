namespace Foundry.Application.Traffic;

/// <summary>
/// A file Foundry cannot read as a HAR: not JSON, no <c>log.entries</c>, nested too deep, a compressed stream broken
/// (E2.17). Its message never quotes the file.
/// </summary>
public sealed class RecordingNotReadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RecordingNotReadable";
}
