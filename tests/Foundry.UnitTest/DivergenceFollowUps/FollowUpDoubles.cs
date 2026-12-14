using System.Globalization;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DivergenceFollowUps;

/// <summary>
/// In-memory doubles of the clock of the divergence decisions, one minute later at each decision, of the divergence
/// settings of the team folders, of the services Microcks holds, and of the path patterns a person confirmed. The
/// divergence decisions are kept by the real journal file; the <c>config.yaml</c> reader is proven by the infrastructure
/// tests, the read of a real Microcks by the integration tests.
/// </summary>
internal sealed class FollowUpDoubles :
    TimeProvider,
    ITeamDivergenceSettingsGateway,
    IMicrocksServicesGateway,
    IPathDecisionJournalGateway
{

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, PathPatternDecided decided, CancellationToken cancellationToken)
    {
        Record(teamSpaceId, decided);
        return ValueTask.CompletedTask;
    }

    public ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Decisions(teamSpaceId));

    public ValueTask<DivergenceHandling> HandlingOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(HandlingOf(teamSpaceId));
    public ValueTask<MicrocksService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<MicrocksService?>(ServiceOf(api));

    public const string Microcks = "https://microcks.preprod.local";

    private readonly Dictionary<TeamSpaceId, DivergenceMode> modes = [];
    private readonly Dictionary<ApiIdentity, DivergenceMode> apiModes = [];
    private readonly Dictionary<DivergenceRule, RuleTreatment> treatments = [];
    private readonly Dictionary<ApiIdentity, string> services = [];
    private readonly Dictionary<TeamSpaceId, List<PathPatternDecided>> paths = [];
    private ContractUpdateMode update = ContractUpdateMode.DocumentedOnly;
    private DateTimeOffset now = DateTimeOffset.Parse("2026-12-04T10:00:00Z", CultureInfo.InvariantCulture);

    public void Mode(TeamSpaceId teamSpaceId, DivergenceMode mode) => modes[teamSpaceId] = mode;

    public void Mode(ApiIdentity api, DivergenceMode mode) => apiModes[api] = mode;

    public void Treat(DivergenceRule rule, RuleTreatment treatment) => treatments[rule] = treatment;

    public void Update(ContractUpdateMode mode) => update = mode;

    public void Service(ApiIdentity api, string identifier) => services[api] = identifier;

    public override DateTimeOffset GetUtcNow() => now = now.AddMinutes(1);

    public DivergenceHandling HandlingOf(TeamSpaceId teamSpaceId) =>
        new(
            new DivergenceModes(modes.GetValueOrDefault(teamSpaceId, DivergenceMode.AlertPullRequestOnDemand), apiModes),
            new DivergencePolicy(new RuleTreatments(treatments), update));

    public void Record(TeamSpaceId teamSpaceId, PathPatternDecided decided) => Of(paths, teamSpaceId).Add(decided);

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId) => [.. paths.GetValueOrDefault(teamSpaceId) ?? []];

    private MicrocksService? ServiceOf(ApiIdentity api) =>
        services.TryGetValue(api, out var identifier)
            ? new MicrocksService(identifier, new Uri(Microcks + "/tests/create?service=" + identifier))
            : null;

    private static List<T> Of<T>(Dictionary<TeamSpaceId, List<T>> byTeam, TeamSpaceId teamSpaceId)
    {
        if (!byTeam.TryGetValue(teamSpaceId, out var kept))
        {
            byTeam[teamSpaceId] = kept = [];
        }
        return kept;
    }
}
