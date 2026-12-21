using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The initialisation of an SDK repository (PRD of the portal P4.10, EP-007): a pull request onto its default branch, from the
/// branch <c>foundry/init-sdk-&lt;stack&gt;</c> (<c>foundry/init-sdk-dotnet</c>, Q4), that proposes the files of the SDK and its
/// manifest. Rather than a commit: the team reviews the first code as any regeneration.
/// </summary>
public sealed record SdkInitialisation(SdkRepository Repository, SdkManifest Manifest)
{
    private const string BranchPrefix = "foundry/init-sdk-";

    /// <summary>The branch of the initialisation of the SDK of this language: <c>foundry/init-sdk-dotnet</c>.</summary>
    public BranchName Branch => BranchOf(Repository.Target.Language);

    /// <summary>The project of the SDK of the API.</summary>
    public SdkProject Project => SdkProject.Of(Repository.Target.Api);

    /// <summary>The branch every initialisation of an SDK in this language opens its pull request from.</summary>
    public static BranchName BranchOf(ClientLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);
        return new BranchName(BranchPrefix + language.Stack);
    }
}
