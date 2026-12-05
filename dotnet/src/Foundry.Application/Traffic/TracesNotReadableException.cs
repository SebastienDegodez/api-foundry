namespace Foundry.Application.Traffic;

/// <summary>An OTLP export Foundry cannot read: not an OTLP trace export (E2.1).</summary>
public sealed class TracesNotReadableException(Exception cause) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TracesNotReadable";
}
