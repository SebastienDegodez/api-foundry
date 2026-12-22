namespace Foundry.Domain.ClientGeneration;

/// <summary>The files of an SDK repository a pull request proposes, in their order (EP-007).</summary>
public sealed class SdkFiles
{
    private readonly IReadOnlyList<SdkFile> files;

    public SdkFiles(IEnumerable<SdkFile> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        this.files = [.. files];
    }

    public IReadOnlyList<SdkFile> All => files;

    /// <summary>These files, then those.</summary>
    public SdkFiles And(SdkFiles others)
    {
        ArgumentNullException.ThrowIfNull(others);
        return new SdkFiles(files.Concat(others.All));
    }
}
