namespace Foundry.Domain.Access;

/// <summary>A right to administer, given to an agent on purpose (A6.8), and the last day it counts, a day of UTC, whole.</summary>
public sealed record AgentAdministration(AgentCharge Charge, DateOnly LastDay)
{
    /// <summary>The days it lasts when its person says nothing.</summary>
    public const int UsualDays = 7;

    /// <summary>The days it lasts at most.</summary>
    public const int MostDays = 30;

    /// <summary>The right given at this instant for this number of days.</summary>
    /// <exception cref="AgentAdministrationTooLongException">It is not between a day and <see cref="MostDays"/>.</exception>
    public static AgentAdministration From(DateTimeOffset now, AgentCharge charge, int days) =>
        days is >= 1 and <= MostDays ? new(charge, DayOf(now).AddDays(days)) : throw new AgentAdministrationTooLongException();

    /// <summary>Whether its last day is over at this instant.</summary>
    public bool IsOverAt(DateTimeOffset now) => DayOf(now) > LastDay;

    private static DateOnly DayOf(DateTimeOffset instant) => DateOnly.FromDateTime(instant.UtcDateTime);
}
