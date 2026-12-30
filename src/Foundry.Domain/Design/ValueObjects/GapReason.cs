namespace Foundry.Domain.Design;

/// <summary>
/// Why a technique could not cover a field: nothing to vary, or no declared validation error response for its invalid
/// values (E1.2). For the messages of an API of events (E1.11), why one has no example: its invalid values are never sent; its
/// channel takes parameters, or it awaits a reply, which the mock of Microcks does not send at its interval; its content is in
/// another document, in another language than JSON Schema, or not described; Microcks would read it as an expression; or it
/// would cut a header at its comma. For the operations of a GraphQL API: its invalid values are never sent, as Microcks answers no
/// error; Microcks would evaluate its answer; an earlier example has the same arguments; Microcks serves no subscription, nor the
/// fields of a root type of another name; no type of the schema answers it. For the methods of a gRPC service: it exchanges a stream, of which
/// an example holds one message; a type of its messages is in no file read; one of them is a value without field, which an examples file
/// of Microcks does not hold. For any contract, why examples are left out: the generation reached its bound (<see cref="ExampleBudget"/>);
/// or a length the contract declares is beyond what an example holds (<see cref="LengthRange"/>).
/// </summary>
public enum GapReason
{
    NoConstraint,
    NoErrorResponse,
    InvalidNotSent,
    ChannelParameters,
    ExpectsReply,
    ContentElsewhere,
    ContentNotJson,
    ContentNotDescribed,
    ReadByMicrocks,
    HeaderSplit,
    TooManyExamples,
    InvalidNotAnswered,
    AnswerReadByMicrocks,
    SameArguments,
    SubscriptionNotServed,
    RootRenamed,
    AnswerNotDescribed,
    TextTooLong,
    StreamNotGenerated,
    TypeNotRead,
    MessageWithoutFields,
}

/// <summary>The written form of a <see cref="GapReason"/>.</summary>
public static class GapReasonExtensions
{
    /// <summary>The reason as written: <c>no-error-response</c>.</summary>
    public static string Text(this GapReason reason) => reason switch
    {
        GapReason.NoConstraint => "no-constraint",
        GapReason.NoErrorResponse => "no-error-response",
        GapReason.InvalidNotSent => "invalid-not-sent",
        GapReason.ChannelParameters => "channel-parameters",
        GapReason.ExpectsReply => "expects-reply",
        GapReason.ContentElsewhere => "content-elsewhere",
        GapReason.ContentNotJson => "content-not-json",
        GapReason.ContentNotDescribed => "content-not-described",
        GapReason.ReadByMicrocks => "read-by-microcks",
        GapReason.HeaderSplit => "header-split",
        GapReason.InvalidNotAnswered => "invalid-not-answered",
        GapReason.AnswerReadByMicrocks => "answer-read-by-microcks",
        GapReason.SameArguments => "same-arguments",
        GapReason.SubscriptionNotServed => "subscription-not-served",
        GapReason.RootRenamed => "root-renamed",
        GapReason.AnswerNotDescribed => "answer-not-described",
        GapReason.TextTooLong => "text-too-long",
        GapReason.StreamNotGenerated => "stream-not-generated",
        GapReason.TypeNotRead => "type-not-read",
        GapReason.MessageWithoutFields => "message-without-fields",
        _ => "too-many-examples",
    };
}
