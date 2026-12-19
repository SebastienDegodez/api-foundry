using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The consuming teams of an API between the old and the new version of a comparison (FR-305, FR-303): each team seen
/// calling either version, migrated when none of its services called the old one (Q1), the team of a service being the
/// team space that declares it, else the service itself (Q5); and apart, the teams subscribed to the API none of whose
/// services is seen, never counted (Q1).
/// </summary>
public sealed class TeamMigrations
{
    private readonly IReadOnlyList<TeamMigration> teams;

    private TeamMigrations(IEnumerable<TeamMigration> teams, IEnumerable<TeamSpaceId> silent)
    {
        this.teams = [.. teams];
        Silent = [.. silent];
    }

    /// <summary>The teams subscribed to the API none of whose services is seen, by name (« abonnée, pas de trafic vu »).</summary>
    public IReadOnlyList<TeamSpaceId> Silent { get; }

    /// <summary>The teams of these calls of the two versions this comparison compares, and the teams subscribed without traffic.</summary>
    public static TeamMigrations Of(VersionComparison comparison, IEnumerable<VersionCall> calls, ServiceTeams declared, ApiSubscriptions subscriptions)
    {
        var versions = comparison.Versions();
        var services = calls.Where(call => call.Api.Name == comparison.Api())
            .GroupBy(call => call.Service)
            .Select(service => new ServiceMigration(service.Key, new MigratingCalls(CallsOf(service, versions.Current), CallsOf(service, versions.Proposed))))
            .Where(service => service.IsSeen());
        var teams = services
            .SelectMany(service => TeamsOf(service.Service, declared).Select(team => (Team: team, Service: service)))
            .GroupBy(seen => seen.Team, StringComparer.Ordinal)
            .Select(team => new TeamMigration(team.Key, [.. team.Select(seen => seen.Service).OrderBy(service => service.Service.Text, StringComparer.Ordinal)]))
            .ToList();
        var named = teams.Select(team => team.Team).ToHashSet(StringComparer.Ordinal);
        return new(teams, subscriptions.TeamsSubscribedTo(comparison.Api()).Where(team => !named.Contains(team.Value)));
    }

    /// <summary>How many teams are migrated.</summary>
    public int Migrated() => teams.Count(team => team.IsMigrated());

    /// <summary>How many teams are seen calling either version.</summary>
    public int Total() => teams.Count;

    /// <summary>The teams that still call the old version, the most calls of it first, then by name.</summary>
    public IEnumerable<TeamMigration> Remaining() => teams
        .Where(team => !team.IsMigrated())
        .OrderByDescending(team => team.OldCalls())
        .ThenBy(team => team.Team, StringComparer.Ordinal);

    private static int CallsOf(IEnumerable<VersionCall> calls, ApiVersion version) => calls.Where(call => call.Api.Version == version).Sum(call => call.Calls);

    /// <summary>The teams of a service: the team spaces that declare it, else the service itself, under its name.</summary>
    private static IEnumerable<string> TeamsOf(ServiceName service, ServiceTeams declared) =>
        declared.TeamsDeclaring(service) is { Count: > 0 } teams ? teams.Select(team => team.Value) : [service.Text];
}

/// <summary>A consuming team, by name, and the calls of each of its services by version.</summary>
public sealed record TeamMigration(string Team, IReadOnlyList<ServiceMigration> Services)
{
    /// <summary>Whether none of its services called the old version (Q1).</summary>
    public bool IsMigrated() => OldCalls() == 0;

    /// <summary>The calls of the old version of all its services.</summary>
    public int OldCalls() => Services.Sum(service => service.Calls.Old);
}

/// <summary>A service and its calls of the old version and of the new one.</summary>
public sealed record ServiceMigration(ServiceName Service, MigratingCalls Calls)
{
    /// <summary>Whether it called either version.</summary>
    public bool IsSeen() => Calls.Old + Calls.New > 0;
}

/// <summary>Calls of the old version and of the new one.</summary>
public sealed record MigratingCalls(int Old, int New);
