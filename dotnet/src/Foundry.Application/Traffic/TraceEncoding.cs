namespace Foundry.Application.Traffic;

/// <summary>
/// The encoding of an OTLP export (E2.1): protobuf, as gRPC and HTTP/protobuf carry it, or JSON, as HTTP/JSON carries
/// it.
/// </summary>
public enum TraceEncoding
{
    Protobuf,
    Json,
}
