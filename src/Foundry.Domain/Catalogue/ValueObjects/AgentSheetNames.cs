using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The names of the sheets of an API for an agent (P5.4), first-class collection: one per group of its operations, in their order, each a file
/// of its own.
/// </summary>
public sealed record AgentSheetNames(ValueList<AgentSheetName> Names)
{
    /// <summary>The title of the operations without a group, beside those that have one.</summary>
    private const string Others = "other-operations";

    /// <summary>The names for these groups, none being that of the operations in no group: alone, they take the name of the API.</summary>
    public static AgentSheetNames Of(ApiName api, IReadOnlyList<string?> groups)
    {
        var ungrouped = groups.Count == 1 ? api.Value : Others;
        return groups.Select(group => AgentSheetName.Of(group ?? ungrouped)).Aggregate(new AgentSheetNames([]), (names, name) => names.With(name));
    }

    private AgentSheetNames With(AgentSheetName name) => new([.. Names, name.Apart(Names)]);
}
