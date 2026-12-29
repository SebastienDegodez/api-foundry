using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The repository an administrator created on their forge and gave to Foundry to hold the SDK of one API in one language
/// (PRD of the portal P4, P4.10, EP-007): Foundry never creates it. Until the owner team initialises it, it is « to
/// initialise ».
/// </summary>
public sealed record SdkRepository(SdkTarget Target, GivenRepository Given)
{
    /// <summary>That repository, by whoever gave it.</summary>
    public SdkRepository(SdkTarget target, RepositoryName repository)
        : this(target, new GivenRepository(repository, null))
    {
    }

    public RepositoryName Repository => Given.Name;

    /// <summary>Who gave it and when; none for one given before Foundry kept it.</summary>
    public SdkGift? Gift => Given.Gift;

    /// <summary>The same repository, given by them.</summary>
    public SdkRepository GivenBy(SdkGift? gift) => this with { Given = Given with { Gift = gift } };

    /// <summary>
    /// Refused with <see cref="SdkLanguageNotOnForgeException"/> when Foundry has no pipeline for its language on its forge: on Azure DevOps, .NET alone.
    /// </summary>
    public void RequireLanguageOnForge()
    {
        if (Repository.Forge == Forge.AzureDevOps && Target.Language != ClientLanguage.CSharp)
        {
            throw new SdkLanguageNotOnForgeException(Target.Language, Repository.Forge);
        }
    }

    /// <summary>Whether this repository is the one of that API in that language.</summary>
    public bool Serves(SdkTarget target) => Target == target;

    /// <summary>Whether this repository is that one, as its forge compares names.</summary>
    public bool Is(RepositoryName repository) => Repository.IsThatOf(repository);
}
