namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The manifest of an SDK repository (<c>.foundry/manifest.json</c>, EP-007): what its code is generated from, and who owns
/// each of its files. The folder Kiota writes and the contract it reads are « generated »: a regeneration alone rewrites them,
/// together; every other file the initialisation proposes is « created once »: the team's from then on, but for the version of the
/// project and the head entry of the changelog, which it says a regeneration writes. It holds no secret. It is the source of truth of the later generations.
/// </summary>
public sealed record SdkManifest(SdkBuild Build, SdkFiles Files)
{
    /// <summary>The folder of the generated code first, then the contract, then each file created once, in the order of the files.</summary>
    public IReadOnlyList<SdkManifestEntry> Entries(SdkProject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        return
        [
            new SdkManifestEntry(project.Generated + "/", SdkOwnership.Generated),
            new SdkManifestEntry(project.Contract, SdkOwnership.Generated),
            .. Files.All.Where(file => !project.IsGenerated(file.Path) && file.Path != project.Contract).Select(file => new SdkManifestEntry(file.Path, project.OwnershipOf(file.Path))),
        ];
    }
}
