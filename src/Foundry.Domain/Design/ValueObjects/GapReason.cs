namespace Foundry.Domain.Design;

/// <summary>
/// Why a technique could not cover a field: nothing to vary, or no declared validation error response for its invalid
/// values (E1.2). For the messages of an API of events (E1.11), why one has no example: its invalid values are never sent; its
/// channel takes parameters, or it awaits a reply, which the mock of Microcks does not send at its interval; its content is in
/// another document, in another language than JSON Schema, or not described; Microcks would read it as an expression; or it
/// would cut a header at its comma. For any contract, why examples are left out: the generation reached its bound (<see cref="ExampleBudget"/>).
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
        _ => "too-many-examples",
    };
}
