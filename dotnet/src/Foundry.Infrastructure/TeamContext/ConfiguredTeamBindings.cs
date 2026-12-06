using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The repositories an administrator bound to each team space (E5.6, §11 Isolation): <c>foundry.github.team-bindings</c>
/// and <c>foundry.azure-devops.team-bindings</c>, comma separated <c>&lt;team space&gt;=&lt;scope&gt;</c> entries
/// (<c>payments-team=payments/*</c>, <c>claims-team=contoso/Claims/claims-api</c>). A team space without binding reaches no
/// repository; the bindings also tell who owns each repository. A malformed entry stops the start, naming its setting.
/// </summary>
public sealed class ConfiguredTeamBindings : ITeamBindings, IInstanceBindings
{
    private const string GitHubSetting = "foundry.github.team-bindings";
    private const string AzureDevOpsSetting = "foundry.azure-devops.team-bindings";

    private readonly IReadOnlyList<TeamBinding> bindings;

    private ConfiguredTeamBindings(IReadOnlyList<TeamBinding> bindings)
    {
        this.bindings = bindings;
    }

    /// <summary>The bindings of the two settings; a missing one binds nothing.</summary>
    public static ConfiguredTeamBindings Of(string? gitHub, string? azureDevOps) =>
        new([.. Read(gitHub, Forge.GitHub, GitHubSetting), .. Read(azureDevOps, Forge.AzureDevOps, AzureDevOpsSetting)]);

    public BoundRepositories RepositoriesOf(TeamSpaceId teamSpaceId) =>
        new(bindings.Where(binding => binding.TeamSpace == teamSpaceId).Select(binding => binding.Scope));

    public RepositoryOwners Owners() => new(bindings);

    private static IEnumerable<TeamBinding> Read(string? setting, Forge forge, string name) =>
        (setting ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => Binding(entry, forge, name));

    private static TeamBinding Binding(string entry, Forge forge, string name)
    {
        var parts = entry.Split('=', 2, StringSplitOptions.TrimEntries);
        try
        {
            return parts is [{ Length: > 0 } teamSpace, var scope]
                ? new TeamBinding(new TeamSpaceId(teamSpace), new RepositoryScope(forge, scope))
                : throw new ArgumentException($"{name}: each entry is <team space>=<scope>, not {entry}", nameof(entry));
        }
        catch (RepositoryLocationInvalidException invalid)
        {
            throw new ArgumentException($"{name}: {entry} binds no repository", nameof(entry), invalid);
        }
    }
}
