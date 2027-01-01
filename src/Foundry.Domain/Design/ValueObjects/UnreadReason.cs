namespace Foundry.Domain.Design;

/// <summary>Why a call of GraphQL gives no example (E2.3), in the order they are met: the first one is told.</summary>
public enum UnreadReason
{
    NoRequestBody,
    QueryNotSent,
    Batch,
    NoResponseBody,
    UnreadableQuery,
    Subscription,
    OutsideSchema,
    UnknownType,
    TooLarge,
}

/// <summary>The written form of an <see cref="UnreadReason"/>: fixed, never an extract of the call.</summary>
public static class UnreadReasonExtensions
{
    /// <summary>The reason as written: <c>no-request-body</c>.</summary>
    public static string Text(this UnreadReason reason) => reason switch
    {
        UnreadReason.NoRequestBody => "no-request-body",
        UnreadReason.QueryNotSent => "query-not-sent",
        UnreadReason.Batch => "batch",
        UnreadReason.NoResponseBody => "no-response-body",
        UnreadReason.UnreadableQuery => "unreadable-query",
        UnreadReason.Subscription => "subscription",
        UnreadReason.OutsideSchema => "outside-schema",
        UnreadReason.UnknownType => "unknown-type",
        _ => "too-large",
    };
}
