using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>What an agent administers for its person (A6.8), in the only team space it is for: a single API, or the roles of the space, never both nor the instance.</summary>
public sealed record AgentCharge
{
    private const string OfRoles = "roles";
    private const string OfApi = "api:";

    private AgentCharge(ApiName? api) => Api = api;

    /// <summary>The roles of the space.</summary>
    public static AgentCharge Roles { get; } = new((ApiName?)null);

    /// <summary>The only API it manages; none when it manages the roles.</summary>
    public ApiName? Api { get; }

    /// <summary>What it administers as the journal and the identity of the agent write it.</summary>
    public string Text => Api is { } api ? OfApi + api.Value : OfRoles;

    public static AgentCharge On(ApiName api) => new(api);

    /// <summary>What this text names; none when it names nothing.</summary>
    public static AgentCharge? Read(string? text) => text switch
    {
        OfRoles => Roles,
        not null when text.StartsWith(OfApi, StringComparison.Ordinal) && text.Length > OfApi.Length => On(new ApiName(text[OfApi.Length..])),
        _ => null,
    };

    /// <summary>The team spaces for which the agent manages this API: none unless it is the one it was given, and its person manages it.</summary>
    public IReadOnlyList<TeamSpaceId> SpacesManaging(ApiName api, UserRights person) => Api == api ? person.SpacesManaging(api) : [];

    /// <summary>The team spaces whose roles the agent manages: none unless it was given them, and its person administers the space.</summary>
    public IReadOnlyList<TeamSpaceId> SpacesAdministered(UserRights person) => Api is null ? person.Roles.ManageableSpaces : [];
}
