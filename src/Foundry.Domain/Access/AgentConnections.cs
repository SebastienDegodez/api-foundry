using Foundry.Domain.SharedKernel;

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

    /// <summary>What its person gave this agent, whether or not it still counts; none when it is not connected.</summary>
    public AgentRights? RightsOf(PersonAgent agent) => last.GetValueOrDefault(agent)?.Answer.Rights;

    /// <summary>Whether this person has an agent connected.</summary>
    public bool AreConnectedFor(PersonId person) => ConnectedFor(person).Count > 0;

    /// <summary>The agents connected, the last to be given its rights first.</summary>
    public IReadOnlyList<AgentEntry> Connected() => EntriesWhere(one => one.Value.Answer.Step is AgentStep.Connection);

    /// <summary>Those of this person.</summary>
    public IReadOnlyList<AgentEntry> ConnectedFor(PersonId person) => [.. Connected().Where(entry => entry.Agent.Person == person)];

    /// <summary>The agent this reference names, connected or not; none when it never presented itself.</summary>
    public PersonAgent? Named(AgentReference reference) => last.Keys.FirstOrDefault(agent => AgentReference.Of(agent) == reference);

    /// <summary>The agents that wait for this person, the last to ask first.</summary>
    public IReadOnlyList<AgentEntry> WaitingFor(PersonId person, DateTimeOffset now) =>
        EntriesWhere(one => one.Key.Person == person && IsWaiting(one.Value, now));

    /// <summary>The entry of an agent that presents itself; none when it is connected or already waits.</summary>
    public AgentEntry? Present(PersonAgent agent, DateTimeOffset now) =>
        last.GetValueOrDefault(agent) is { } known && (known.Answer.Step is AgentStep.Connection || IsWaiting(known, now)) ? null : EntryOf(agent, AgentAnswer.Asking, new RoleTrace(agent.Client.Id, now));

    /// <summary>The entry that answers an agent that waits.</summary>
    /// <exception cref="AgentNotWaitingException">It does not wait.</exception>
    public AgentEntry Answer(PersonAgent agent, AgentAnswer answer, RoleTrace trace) =>
        last.GetValueOrDefault(agent) is { } known && IsWaiting(known, trace.At) ? EntryOf(agent, answer, trace) : throw new AgentNotWaitingException();

    /// <summary>The entry that has a connected agent read, or also propose, in the team space it is connected for; none when it does already. What it administers stays.</summary>
    /// <exception cref="AgentNotFoundException">It is not connected, or no longer for this team space.</exception>
    public AgentEntry? Change(PersonAgent agent, TokenScope given, RoleTrace trace) => Change(agent, given.Space, held => new AgentRights(given, held.Administration), trace);

    /// <summary>The entry that gives a connected agent this right to administer in the team space it is connected for, in place of the one it has; none when it is the same.</summary>
    /// <exception cref="AgentNotFoundException">It is not connected, or no longer for this team space.</exception>
    public AgentEntry? Administer(PersonAgent agent, TeamSpaceId space, AgentAdministration given, RoleTrace trace) =>
        Change(agent, space, held => held with { Administration = given }, trace);

    /// <summary>The entry after which a connected agent administers nothing; none when it does already.</summary>
    /// <exception cref="AgentNotFoundException">It is not connected.</exception>
    public AgentEntry? AdministerNothing(PersonAgent agent, RoleTrace trace) => Change(agent, RightsOf(agent)?.Scope.Space, held => held with { Administration = null }, trace);

    /// <summary>The entry that takes everything back from a connected agent: it may ask its person again.</summary>
    /// <exception cref="AgentNotFoundException">It is not connected.</exception>
    public AgentEntry Disconnect(PersonAgent agent, RoleTrace trace) =>
        RightsOf(agent) is null ? throw new AgentNotFoundException() : EntryOf(agent, AgentAnswer.Disconnection, trace);

    private List<AgentEntry> EntriesWhere(Func<KeyValuePair<PersonAgent, AgentMoment>, bool> kept) =>
        [.. last.Where(kept).Select(one => new AgentEntry(one.Key, one.Value)).OrderByDescending(entry => entry.Moment.Trace.At)];

    private AgentEntry? Change(PersonAgent agent, TeamSpaceId? space, Func<AgentRights, AgentRights> change, RoleTrace trace)
    {
        if (RightsOf(agent) is not { } held || held.Scope.Space != space)
        {
            throw new AgentNotFoundException();
        }

        var rights = change(held);
        return rights == held ? null : EntryOf(agent, AgentAnswer.Connection(rights), trace);
    }

    private static AgentEntry EntryOf(PersonAgent agent, AgentAnswer answer, RoleTrace trace) => new(agent, new AgentMoment(answer, trace));

    private static bool IsWaiting(AgentMoment known, DateTimeOffset now) => known.Answer.Step is AgentStep.Asking && now < known.Trace.At + LongestWait;
}
