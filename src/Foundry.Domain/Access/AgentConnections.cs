namespace Foundry.Domain.Access;

/// <summary>
/// The agents of the people of the instance (A6.5): what the entries of their journal, in the order they were recorded, make of them. The last
/// entry of an agent holds.
/// </summary>
public sealed class AgentConnections
{
    /// <summary>How long an agent waits for its person: past it, it asks again.</summary>
    public static readonly TimeSpan LongestWait = TimeSpan.FromHours(1);

    private readonly IReadOnlyDictionary<PersonAgent, AgentMoment> last;

    private AgentConnections(IReadOnlyDictionary<PersonAgent, AgentMoment> last) => this.last = last;

    /// <summary>The agents these entries, in the order they were recorded, tell.</summary>
    public static AgentConnections Of(IEnumerable<AgentEntry> entries) =>
        new(entries.GroupBy(entry => entry.Agent).ToDictionary(entry => entry.Key, entry => entry.Last().Moment));

    /// <summary>What this agent may do, as its person ticked it; none when it is not connected.</summary>
    public TokenScope? ScopeOf(PersonAgent agent) => last.GetValueOrDefault(agent)?.Answer.Scope;

    /// <summary>Whether this person has an agent connected.</summary>
    public bool AreConnectedFor(PersonId person) => last.Any(one => one.Key.Person == person && one.Value.Answer.Step is AgentStep.Connection);

    /// <summary>The agents that wait for this person, the last to ask first.</summary>
    public IReadOnlyList<AgentEntry> WaitingFor(PersonId person, DateTimeOffset now) =>
        [.. last.Where(one => one.Key.Person == person && IsWaiting(one.Value, now)).Select(one => new AgentEntry(one.Key, one.Value)).OrderByDescending(entry => entry.Moment.At)];

    /// <summary>The entry of an agent that presents itself; none when it is connected or already waits.</summary>
    public AgentEntry? Present(PersonAgent agent, DateTimeOffset now) =>
        last.GetValueOrDefault(agent) is { } known && (known.Answer.Step is AgentStep.Connection || IsWaiting(known, now)) ? null : EntryOf(agent, AgentAnswer.Asking, now);

    /// <summary>The entry that answers an agent that waits.</summary>
    /// <exception cref="AgentNotWaitingException">It does not wait.</exception>
    public AgentEntry Answer(PersonAgent agent, AgentAnswer answer, DateTimeOffset now) =>
        last.GetValueOrDefault(agent) is { } known && IsWaiting(known, now) ? EntryOf(agent, answer, now) : throw new AgentNotWaitingException();

    private static AgentEntry EntryOf(PersonAgent agent, AgentAnswer answer, DateTimeOffset now) => new(agent, new AgentMoment(answer, now));

    private static bool IsWaiting(AgentMoment known, DateTimeOffset now) => known.Answer.Step is AgentStep.Asking && now < known.At + LongestWait;
}
