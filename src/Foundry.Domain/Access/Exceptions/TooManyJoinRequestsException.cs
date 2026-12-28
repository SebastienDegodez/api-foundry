namespace Foundry.Domain.Access;

/// <summary>Refusal: a person makes a bounded number of requests in a day (<see cref="JoinRequests.MostInADay"/>), so that nobody floods the administrators.</summary>
public sealed class TooManyJoinRequestsException(int retryAfterSeconds) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TooManyJoinRequests";

    /// <summary>The whole seconds after which the oldest request that counts is a day old.</summary>
    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}
