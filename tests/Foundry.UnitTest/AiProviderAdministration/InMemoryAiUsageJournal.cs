using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.AiProviderAdministration;

/// <summary>
/// The AI usage journal of the acceptance tests, in memory (internal gateway, in-memory by policy), one list per team
/// space, each call stamped one minute after the one before from a fixed time; a team space's journal can be made to keep
/// nothing, as a full disk would. The file journal is proven apart.
/// </summary>
internal sealed class InMemoryAiUsageJournal : IAiUsageJournalGateway
{
    internal static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-12-04T09:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

    private readonly Dictionary<TeamSpaceId, List<AiCallEntry>> journals = [];
    private readonly HashSet<TeamSpaceId> refusing = [];
    private int kept;

    /// <summary>From now on, this team space's journal keeps nothing.</summary>
    public void Refuses(TeamSpaceId teamSpaceId) => refusing.Add(teamSpaceId);

    private bool Record(TeamSpaceId teamSpaceId, AiCalled call)
    {
        if (refusing.Contains(teamSpaceId))
        {
            return false;
        }
        if (!journals.TryGetValue(teamSpaceId, out var entries))
        {
            entries = journals[teamSpaceId] = [];
        }
        entries.Add(new AiCallEntry(teamSpaceId, Start.AddSeconds(60L * kept++), call));
        return true;
    }

    private bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader)
    {
        foreach (var entry in Calls(teamSpaceId).Where(entry => entry.At >= since))
        {
            reader(entry);
        }
        return true;
    }

    /// <summary>Every call the team space's journal keeps, oldest first.</summary>
    public IReadOnlyList<AiCallEntry> Calls(TeamSpaceId teamSpaceId) => [.. journals.GetValueOrDefault(teamSpaceId) ?? []];

    private IReadOnlyList<TeamSpaceId> TeamSpaces() => [.. journals.Keys];

    public ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken) => ValueTask.FromResult(Record(teamSpaceId, call));

    public ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Read(teamSpaceId, since, reader));

    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => ValueTask.FromResult(TeamSpaces());
}
