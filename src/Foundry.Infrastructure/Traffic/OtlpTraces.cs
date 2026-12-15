using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// The anti-corruption layer of OTLP (E2.1): an export read in its encoding, protobuf by <see cref="OtlpProtobufTraces"/>
/// (gRPC and HTTP/protobuf), JSON by <see cref="OtlpJsonTraces"/> (HTTP/JSON); both give the same spans of the same
/// export, under the same bounds.
/// </summary>
internal sealed class OtlpTraces : ITraceReaderGateway
{
    public IReadOnlyList<Span> Spans(TraceEncoding encoding, ReadOnlyMemory<byte> payload) => encoding switch
    {
        TraceEncoding.Protobuf => OtlpProtobufTraces.Spans(payload),
        TraceEncoding.Json => OtlpJsonTraces.Spans(payload),
        _ => throw new ArgumentOutOfRangeException(nameof(encoding), encoding, null),
    };

    /// <summary>Pure: the spans of the export, read in memory, nothing awaited.</summary>
    public ValueTask<IReadOnlyList<Span>> SpansAsync(TraceEncoding encoding, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Spans(encoding, payload));
}
