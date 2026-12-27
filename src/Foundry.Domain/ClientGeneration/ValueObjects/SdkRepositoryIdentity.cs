namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What a forge knows the repository of this name by now (EP-007): its identifier, which neither a fork nor a repository created
/// again under the same name shares with it, and its default branch. Read by name, it is the one of whoever holds the name:
/// whether it is still the repository Foundry knew is for <see cref="SdkContractImports.Recognises"/>.
/// </summary>
public sealed record SdkRepositoryIdentity(string Id, RegenerationBranch Branch)
{
    /// <summary>The repository of a forge whose tokens name no pipeline.</summary>
    public SdkRepositoryIdentity(string id, string defaultBranch)
        : this(id, new RegenerationBranch(defaultBranch, null))
    {
    }

    /// <summary>
    /// The identifier of a repository in its organisation, on Azure DevOps, where each organisation signs for its own: an organisation imported from the
    /// copy of another one may hold the same identifiers.
    /// </summary>
    public static string In(string organisation, string repository) => organisation + "/" + repository;

    /// <summary>
    /// Whether this run is a regeneration of this repository, on its default branch, by its own pipeline on Azure DevOps. The forge says which branch it
    /// is on; that the commit it runs was merged there is not checked.
    /// </summary>
    public bool Admits(PipelineRun run) => run.RepositoryId == Id && run.Trigger.RegeneratesOn(Branch);
}
