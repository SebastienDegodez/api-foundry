namespace Foundry.Domain.Access;

/// <summary>What is kept of the calls of an agent (A6.11): whole days, in UTC.</summary>
public static class AgentHistory
{
    /// <summary>How many days a call is kept after its own.</summary>
    public const int DaysKept = 90;

    /// <summary>The calls kept of one agent in one day: past them, those of that day are not kept, so that an agent that calls without end neither fills the storage nor pushes out what it did before.</summary>
    public const int MostADay = 2000;

    /// <summary>The oldest day still kept at this instant.</summary>
    public static DateOnly OldestKept(DateTimeOffset now) => DayOf(now).AddDays(-DaysKept);

    /// <summary>The day this instant is in.</summary>
    public static DateOnly DayOf(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);
}
