using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.PathPatternDecisions;

/// <summary>
/// In-memory doubles of the path decision journal, its clock, one minute later at each decision, and the team folder's
/// dictionaries. The journal file is proven by the infrastructure tests.
/// </summary>
internal sealed class InMemoryPathDecisions : TimeProvider, IPathDecisionJournalGateway, ITeamFolderGateway
{
    private readonly Dictionary<TeamSpaceId, List<PathPatternDecided>> journal = [];
    private readonly Dictionary<TeamSpaceId, List<TeamDictionary>> dictionaries = [];
    private DateTimeOffset now = DateTimeOffset.Parse("2026-12-03T15:00:00Z", CultureInfo.InvariantCulture);

    public void AddDictionary(TeamSpaceId teamSpaceId, TeamDictionary dictionary) => Of(dictionaries, teamSpaceId).Add(dictionary);

    public void Record(TeamSpaceId teamSpaceId, PathPatternDecided decided) => Of(journal, teamSpaceId).Add(decided);

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId) => [.. journal.GetValueOrDefault(teamSpaceId) ?? []];

    public override DateTimeOffset GetUtcNow() => now = now.AddMinutes(1);

    public TeamConfiguration Configuration(TeamSpaceId teamSpaceId) =>
        throw new NotSupportedException("path patterns never read the team configuration");

    public DictionaryNames Dictionaries(TeamSpaceId teamSpaceId) => new(ReadDictionaries(teamSpaceId).Select(dictionary => dictionary.Name));

    public IReadOnlyList<TeamDictionary> ReadDictionaries(TeamSpaceId teamSpaceId) => [.. dictionaries.GetValueOrDefault(teamSpaceId) ?? []];

    private static List<T> Of<T>(Dictionary<TeamSpaceId, List<T>> lists, TeamSpaceId teamSpaceId)
    {
        if (!lists.TryGetValue(teamSpaceId, out var list))
        {
            lists[teamSpaceId] = list = [];
        }
        return list;
    }
}
