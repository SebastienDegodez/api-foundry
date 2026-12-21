namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The manifest of an SDK repository (<c>.foundry/manifest.json</c>, EP-007): what its code is generated from, and who owns
/// each of its files. The folder Kiota writes is « generated »: Foundry alone rewrites it; every other file the
/// initialisation proposes is « created once »: the team's from then on. It holds no secret. It is the source of truth of the
/// later generations.
/// </summary>
public sealed record SdkManifest(SdkBuild Build, SdkFiles Files)
{
    /// <summary>The folder of the generated code first, then each file created once, in the order of the files.</summary>
    public IReadOnlyList<SdkManifestEntry> Entries(SdkProject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        return
        [
            new SdkManifestEntry(project.Generated + "/", SdkOwnership.Generated),
            .. Files.All.Where(file => !project.IsGenerated(file.Path)).Select(file => new SdkManifestEntry(file.Path, SdkOwnership.CreatedOnce)),
        ];
    }
}
