using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The branch the CI of an SDK repository opens its pull request of regeneration from (EP-007), one per language:
/// <c>foundry/regenerate-sdk-dotnet</c>, as the workflow Foundry gives the repository names it.
/// </summary>
public static class SdkRegenerationBranch
{
    private const string Prefix = "foundry/regenerate-sdk-";

    public static BranchName Of(ClientLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);
        return new BranchName(Prefix + language.Stack);
    }
}
