using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// Port: reads the spans of one OTLP export (Anti-Corruption Layer over the OpenTelemetry protocol, E2.1): their kind and
/// attributes, nothing of the protocol's own types, the same spans whatever its encoding. Refuses a payload it cannot
/// read in that encoding with <see cref="TracesNotReadableException"/>, one holding more than its bytes allow with
/// <see cref="TracesTooLargeException"/>.
/// </summary>
public interface ITraceReaderGateway
{
    /// <summary>
    /// The spans of the export these bytes hold in this encoding: the caller bounds them (E2.1). The core reads no
    /// stream (no <c>System.IO</c>): the entry point reads the bounded body and hands its bytes over.
    /// </summary>
    IReadOnlyList<Span> Spans(TraceEncoding encoding, ReadOnlyMemory<byte> payload);

    /// <summary>The async twin of <see cref="Spans"/>: the same spans, read without blocking a thread.</summary>
    ValueTask<IReadOnlyList<Span>> SpansAsync(TraceEncoding encoding, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken);
}
