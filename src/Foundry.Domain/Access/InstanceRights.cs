using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>Everything the administrators decided in every team space of the instance (A2.2): the roles, and the rights on single APIs.</summary>
public sealed class InstanceRights
{
    /// <summary>Nothing was ever decided: each team is contributor of its own space.</summary>
    public static readonly InstanceRights Undecided = Of(InstanceRoles.Undecided, []);

    private readonly InstanceRoles roles;
    private readonly IReadOnlyList<ApiRights> onApis;

    private InstanceRights(InstanceRoles roles, IEnumerable<ApiRights> onApis)
    {
        this.roles = roles;
        this.onApis = [.. onApis];
    }

    /// <summary>These roles, and the rights given on single APIs of each team space.</summary>
    public static InstanceRights Of(InstanceRoles roles, IEnumerable<ApiRights> onApis) => new(roles, onApis);

    /// <summary>The same rights, those in the spaces archived giving nothing until they are restored (A2.2).</summary>
    public InstanceRights Archiving(ArchivedSpaces archived) => new(roles.Archiving(archived), onApis.Where(rights => !archived.Contain(rights.Space)));

    /// <summary>What a person who is all of these, their groups and their address, may do.</summary>
    public UserRights HeldBy(IReadOnlyList<RoleHolder> person) =>
        new(roles.HeldBy(person), onApis.SelectMany(rights => rights.InForce().Where(given => person.Contains(given.Change.On.Holder)).Select(given => (rights.Space, given))));
}
