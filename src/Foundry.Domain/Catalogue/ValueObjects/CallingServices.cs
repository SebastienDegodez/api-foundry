using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The services seen calling an operation, by name, in their order, first-class collection (FR-303).</summary>
public sealed class CallingServices : IEnumerable<ServiceName>
{
    private readonly IReadOnlyList<ServiceName> services;

    private CallingServices(IEnumerable<ServiceName> services)
    {
        this.services = [.. services];
    }

    public static CallingServices None { get; } = new([]);

    public static CallingServices Of(IEnumerable<ServiceName> services) => new(services);

    /// <summary>Whether no service is named.</summary>
    public bool IsEmpty() => services.Count == 0;

    /// <summary>The team spaces that declare one of these services (Q1): none for a service no team declares.</summary>
    public IEnumerable<TeamSpaceId> TeamsAmong(ServiceTeams teams) => services.SelectMany(teams.TeamsDeclaring);

    /// <summary>Those of these services this team space declares, in their order.</summary>
    public CallingServices DeclaredBy(TeamSpaceId team, ServiceTeams teams) => new(services.Where(service => teams.TeamsDeclaring(service).Contains(team)));

    public IEnumerator<ServiceName> GetEnumerator() => services.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
