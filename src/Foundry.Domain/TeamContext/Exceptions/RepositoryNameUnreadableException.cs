namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal: what was typed names no repository of a forge (A2.8): <c>owner/name</c> on GitHub, <c>organization/project/repository</c>
/// on Azure DevOps, as the settings of the instance write it; neither an address nor every repository of an owner.
/// </summary>
public sealed class RepositoryNameUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryNameUnreadable";
}
