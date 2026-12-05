namespace Foundry.Domain.Design;

/// <summary>Why the design reports an operation.</summary>
public sealed record DesignNoticeReason
{
    private DesignNoticeReason(string text) => Text = text;

    /// <summary>The operation declares no error response: no error example is invented (E1.2).</summary>
    public static DesignNoticeReason NoDeclaredErrorResponse { get; } = new("NoDeclaredErrorResponse");

    /// <summary>
    /// The operation's request offers a stream (<c>stream</c>) that no response describes (<c>text/event-stream</c>): no
    /// streaming example is invented (E1.4).
    /// </summary>
    public static DesignNoticeReason StreamingNotDescribed { get; } = new("StreamingNotDescribed");

    /// <summary>The reason as the published language and the message files name it.</summary>
    public string Text { get; }
}
