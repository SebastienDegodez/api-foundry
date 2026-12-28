namespace Foundry.Domain.Access;

/// <summary>
/// A creation asked with an idempotency key: an agent that did not receive the answer asks again with the same key, and what it asked
/// is never made twice. A call Foundry refused made nothing: it is forgotten, and asking again makes it.
/// </summary>
public sealed class RepeatableCall(RepeatableCallId id, CallRecord record)
{
    /// <summary>How long a call without an answer holds its key: past it, Foundry stopped before the end.</summary>
    public static readonly TimeSpan LongestRun = TimeSpan.FromHours(1);

    /// <summary>How long an answer is given again.</summary>
    public static readonly TimeSpan Memory = TimeSpan.FromHours(24);

    public RepeatableCallId Id { get; } = id;

    /// <summary>What it asks, and what is known of its end.</summary>
    public CallRecord Record { get; } = record;

    /// <summary>A call that starts.</summary>
    public static RepeatableCall Started(RepeatableCallId id, CallPrint print) => new(id, new CallRecord(print, CallAnswer.Awaited));

    /// <summary>The instant until which it is remembered, seen from now.</summary>
    public DateTimeOffset RememberedUntil(DateTimeOffset now) => now + (Record.Answer.Progress is CallProgress.Running ? LongestRun : Memory);

    /// <summary>The first answer, for a call that asks the same again.</summary>
    /// <exception cref="IdempotencyKeyReusedException">The key served for something else.</exception>
    /// <exception cref="FirstCallRunningException">The first call has no answer yet.</exception>
    /// <exception cref="SecretShownOnceException">The first answer held a secret, shown that once.</exception>
    public string AnswerTo(CallPrint asked)
    {
        if (asked != Record.Print)
        {
            throw new IdempotencyKeyReusedException();
        }

        return Record.Answer switch
        {
            { Progress: CallProgress.Answered, Text: { } text } => text,
            { Progress: CallProgress.AnsweredOnce } => throw new SecretShownOnceException(),
            _ => throw new FirstCallRunningException(),
        };
    }
}
