namespace Foundry.Api.Traffic;

/// <summary>A request, or its inflated body, larger than the receiver reads.</summary>
internal sealed class PayloadTooLargeException() : Exception("Payload too large");

/// <summary>A request whose body did not arrive whole within the read timeout.</summary>
internal sealed class ReadTimeoutException() : Exception("Read timeout");

/// <summary>A request its sender closed or reset before it was read whole (vert.x's <c>HttpClosedException</c>, <c>StreamResetException</c>).</summary>
internal sealed class ReadClosedException(Exception cause) : Exception("Closed or reset by its sender", cause);

/// <summary>A gRPC call that holds not exactly one whole message.</summary>
internal sealed class NotOneMessageException() : Exception("A gRPC Export call holds one whole message");
