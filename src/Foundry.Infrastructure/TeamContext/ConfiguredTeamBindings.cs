using Foundry.Application.TeamSpace;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The repositories an administrator bound to each team space (E5.6, §11 Isolation), set by
/// <c>foundry.github.team-bindings</c> (<c>&lt;team space&gt;=&lt;owner&gt;/*</c> or <c>&lt;owner&gt;/&lt;repository&gt;</c>)
/// and <c>foundry.azure-devops.team-bindings</c> (<c>&lt;team space&gt;=&lt;organization&gt;/*</c>,
/// <c>&lt;organization&gt;/&lt;project&gt;/*</c> or <c>&lt;organization&gt;/&lt;project&gt;/&lt;repository&gt;</c>), comma
/// separated: a team space without binding reaches no repository. They also tell the team that owns each repository, hence
/// each API (API ownership rule). A malformed entry stops the start, naming its setting.
/// </summary>
public sealed class ConfiguredTeamBindings : ITeamBindings, IInstanceBindings
{
    private readonly IReadOnlyList<TeamBinding> entries;

    public ConfiguredTeamBindings(IEnumerable<string> gitHub, IEnumerable<string> azureDevOps)
    {
        entries = [.. Bindings(gitHub, Forge.GitHub), .. Bindings(azureDevOps, Forge.AzureDevOps)];
    }

    /// <summary>The bindings of two comma separated settings; a missing one binds nothing.</summary>
    public static ConfiguredTeamBindings Of(string? gitHub, string? azureDevOps) => new(Entries(gitHub), Entries(azureDevOps));

    public BoundRepositories RepositoriesOf(TeamSpaceId teamSpaceId) =>
        new(entries.Where(entry => entry.TeamSpace == teamSpaceId).Select(entry => entry.Scope));

    /// <summary>The owner of each repository: the team the narrowest binding names.</summary>
    public RepositoryOwners Owners() => new(entries);

    private static string[] Entries(string? setting) =>
        (setting ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static IEnumerable<TeamBinding> Bindings(IEnumerable<string> entries, Forge forge) =>
        entries.Select(entry => entry.Trim()).Where(entry => entry.Length > 0).Select(entry => Binding(entry, forge));

    private static TeamBinding Binding(string entry, Forge forge)
    {
        var equals = entry.IndexOf('=', StringComparison.Ordinal);
        if (equals <= 0)
        {
            throw Malformed(entry, forge, null);
        }

        try
        {
            return new TeamBinding(new TeamSpaceId(entry[..equals].Trim()), new RepositoryScope(forge, entry[(equals + 1)..].Trim()));
        }
        catch (RepositoryLocationInvalidException invalid)
        {
            throw Malformed(entry, forge, invalid);
        }
    }

    private static ArgumentException Malformed(string entry, Forge forge, Exception? cause) => new(
        forge == Forge.GitHub
            ? "foundry.github.team-bindings: each entry is <team space>=<owner>/* or <owner>/<repository>: " + entry
            : "foundry.azure-devops.team-bindings: each entry is <team space>=<organization>/*, <organization>/<project>/* or <organization>/<project>/<repository>: " + entry,
        cause);
}
