namespace Foundry.Domain.Access;

/// <summary>The print of what a call asks: two calls that ask the same have the same one.</summary>
public sealed record CallPrint(string Value);

/// <summary>Where a call that can be asked again stands.</summary>
public enum CallProgress
{
    /// <summary>It started, and nobody knows its end yet.</summary>
    Running,

    /// <summary>It made what was asked, and its answer is kept.</summary>
    Answered,

    /// <summary>It made what was asked, and its answer held a secret shown that once: it is not kept.</summary>
    AnsweredOnce,
}

/// <summary>What is kept of the end of a call: where it stands, and its answer when it is kept.</summary>
public sealed record CallAnswer(CallProgress Progress, string? Text)
{
    /// <summary>No answer yet.</summary>
    public static CallAnswer Awaited { get; } = new(CallProgress.Running, null);

    /// <summary>An answer that held a secret: that it was given is known, never what it said.</summary>
    public static CallAnswer NeverRepeated { get; } = new(CallProgress.AnsweredOnce, null);

    /// <summary>The answer to give again.</summary>
    public static CallAnswer Of(string text) => new(CallProgress.Answered, text);
}

/// <summary>What is remembered of a call: the print of what it asked, and its answer.</summary>
public sealed record CallRecord(CallPrint Print, CallAnswer Answer);
