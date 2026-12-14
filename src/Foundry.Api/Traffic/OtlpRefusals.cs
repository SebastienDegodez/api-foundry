namespace Foundry.Api.Traffic;

/// <summary>A request, or its inflated body, larger than the receiver reads.</summary>
internal sealed class PayloadTooLargeException : Exception
{
    // Stryker disable once String : exception message, answered by its status and the OTLP answer's own text, never read
    public PayloadTooLargeException()
        : base("Payload too large")
    {
    }
}

/// <summary>A request whose body did not arrive whole within the read timeout.</summary>
internal sealed class ReadTimeoutException : Exception
{
    // Stryker disable once String : exception message, answered by its status and the OTLP answer's own text, never read
    public ReadTimeoutException()
        : base("Read timeout")
    {
    }
}

/// <summary>A request its sender closed or reset before it was read whole (vert.x's <c>HttpClosedException</c>, <c>StreamResetException</c>).</summary>
internal sealed class ReadClosedException : Exception
{
    // Stryker disable once String : exception message, the connection is gone and nothing is answered
    public ReadClosedException(Exception cause)
        : base("Closed or reset by its sender", cause)
    {
    }
}

/// <summary>A gRPC call that holds not exactly one whole message.</summary>
internal sealed class NotOneMessageException : Exception
{
    // Stryker disable once String : exception message, answered by its status and the OTLP answer's own text, never read
    public NotOneMessageException()
        : base("A gRPC Export call holds one whole message")
    {
    }
}
