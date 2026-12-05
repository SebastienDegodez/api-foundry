namespace Foundry.Domain.Design;

/// <summary>Why the design reports an operation.</summary>
public enum DesignNoticeReason
{
    /// <summary>The operation declares no error response: no error example is invented (E1.2).</summary>
    NoDeclaredErrorResponse,

    /// <summary>
    /// The operation's request offers a stream (<c>stream</c>) that no response describes (<c>text/event-stream</c>): no
    /// streaming example is invented (E1.4).
    /// </summary>
    StreamingNotDescribed,
}

/// <summary>The written form of a <see cref="DesignNoticeReason"/>.</summary>
public static class DesignNoticeReasonExtensions
{
    /// <summary>The reason as the published language and the message files name it.</summary>
    public static string Text(this DesignNoticeReason reason) => reason.ToString();
}
