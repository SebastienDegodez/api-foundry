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
        IReadOnlyList<TeamMigration> teams = [.. TeamsOf(ServicesOf(comparison, calls), declared)];
        var named = teams.Select(team => team.Team).ToHashSet();
        return new(teams, subscriptions.TeamsSubscribedTo(comparison.Api()).Where(team => !named.Contains(ConsumingTeam.Of(team))));
    }

    /// <summary>How many teams are migrated.</summary>
    public int Migrated() => teams.Count(team => team.IsMigrated());

    /// <summary>How many teams are seen calling either version.</summary>
    public int Total() => teams.Count;

    /// <summary>The teams that still call the old version, the most calls of it first, then by name.</summary>
    public IEnumerable<TeamMigration> Remaining() => teams
        .Where(team => !team.IsMigrated())
        .OrderByDescending(team => team.OldCalls())
        .ThenBy(team => team.Team, ConsumingTeam.ByName);

    /// <summary>Each service calling either version this comparison compares, and its calls of each.</summary>
    private static IEnumerable<ServiceMigration> ServicesOf(VersionComparison comparison, IEnumerable<VersionCall> calls) =>
        calls.Where(call => comparison.Compares(call.Api))
            .GroupBy(call => call.Service)
            .Select(service => new ServiceMigration(service.Key, MigratingCalls.Of(service, comparison.Versions())));

    /// <summary>Each team of these services, with its services by name (Q5).</summary>
    private static IEnumerable<TeamMigration> TeamsOf(IEnumerable<ServiceMigration> services, ServiceTeams declared) =>
        services
            .SelectMany(service => ConsumingTeam.Of(service.Service, declared).Select(team => (Team: team, Service: service)))
            .GroupBy(seen => seen.Team, seen => seen.Service)
            .Select(team => TeamMigration.Of(team.Key, team));
}

/// <summary>A consuming team, by name: a team space that declares a service, else the service itself (Q5).</summary>
public sealed record ConsumingTeam(string Name)
{
    /// <summary>By name, in ordinal order.</summary>
    internal static IComparer<ConsumingTeam> ByName { get; } = Comparer<ConsumingTeam>.Create((one, other) => string.CompareOrdinal(one.Name, other.Name));

    /// <summary>The team of this team space.</summary>
    internal static ConsumingTeam Of(TeamSpaceId team) => new(team.Value);

    /// <summary>The teams of a service: the team spaces that declare it, else the service itself, under its name.</summary>
    internal static IEnumerable<ConsumingTeam> Of(ServiceName service, ServiceTeams declared) =>
        declared.TeamsDeclaring(service) is { Count: > 0 } teams ? teams.Select(Of) : [new(service.Text)];
}

/// <summary>A consuming team and the calls of each of its services by version.</summary>
public sealed record TeamMigration(ConsumingTeam Team, IReadOnlyList<ServiceMigration> Services)
{
    /// <summary>This team and its services, by name.</summary>
    internal static TeamMigration Of(ConsumingTeam team, IEnumerable<ServiceMigration> services) =>
        new(team, [.. services.Order(ServiceMigration.ByName)]);

    /// <summary>Whether none of its services called the old version (Q1).</summary>
    public bool IsMigrated() => OldCalls() == 0;

    /// <summary>The calls of the old version of all its services.</summary>
    public int OldCalls() => Services.Sum(service => service.OldCalls());
}

/// <summary>A service and its calls of the old version and of the new one.</summary>
public sealed record ServiceMigration(ServiceName Service, MigratingCalls Calls)
{
    /// <summary>By the name of the service, in ordinal order.</summary>
    internal static IComparer<ServiceMigration> ByName { get; } = Comparer<ServiceMigration>.Create((one, other) => string.CompareOrdinal(one.Service.Text, other.Service.Text));

    /// <summary>Its calls of the old version.</summary>
    public int OldCalls() => Calls.Old;
}

/// <summary>Calls of the old version and of the new one.</summary>
public sealed record MigratingCalls(int Old, int New)
{
    /// <summary>The calls of the version in force and of the version proposed among these.</summary>
    internal static MigratingCalls Of(IEnumerable<VersionCall> calls, ComparedVersions versions) =>
        new(calls.Where(call => call.IsOf(versions.Current)).Sum(call => call.Calls), calls.Where(call => call.IsOf(versions.Proposed)).Sum(call => call.Calls));
}
