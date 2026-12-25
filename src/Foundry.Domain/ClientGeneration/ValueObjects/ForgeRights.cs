namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The rights Foundry's application holds on a repository, as its forge grants them, read without any token of a person
/// (EP-007). An SDK repository needs, on GitHub, <c>contents</c>, <c>pull_requests</c> and <c>workflows</c> in writing: the
/// initialisation writes its code and its CI in a pull request; on Azure DevOps, those of <see cref="AzureDevOpsRight.SdkNeeds"/>:
/// Foundry also creates the pipeline and runs it.
/// </summary>
public sealed class ForgeRights
{
    /// <summary>The rights an SDK repository of GitHub needs, in the order a refusal names them.</summary>
    private static readonly string[] GitHubNeeds = ["contents: write", "pull_requests: write", "workflows: write"];

    private readonly IReadOnlyList<string> needs;
    private readonly HashSet<string> held;

    /// <summary>The rights the installation of the GitHub App holds in writing.</summary>
    public ForgeRights(IEnumerable<string> writable)
        : this(GitHubNeeds, writable.Select(right => right + ": write"))
    {
    }

    private ForgeRights(IReadOnlyList<string> needs, IEnumerable<string> held)
    {
        this.needs = needs;
        this.held = new HashSet<string>(held, StringComparer.Ordinal);
    }

    /// <summary>The rights Foundry's identity holds on Azure DevOps, each a code of <see cref="AzureDevOpsRight"/>.</summary>
    public static ForgeRights OnAzureDevOps(IEnumerable<string> held) => new(AzureDevOpsRight.SdkNeeds, held);

    /// <summary>
    /// Refused with <see cref="SdkRepositoryRightMissingException"/>, naming each right missing (<c>workflows: write</c>,
    /// <c>code.write</c>), when one is.
    /// </summary>
    public void RequireSdkRights()
    {
        var missing = needs.Where(right => !held.Contains(right)).ToArray();
        if (missing.Length > 0)
        {
            throw new SdkRepositoryRightMissingException(missing);
        }
    }
}
