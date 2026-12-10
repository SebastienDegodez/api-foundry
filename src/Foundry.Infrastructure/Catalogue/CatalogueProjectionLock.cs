using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// One replica projects the catalogue at a time (FR-101): a pass runs under the exclusive lock of
/// <c>.catalogue/projection.lock</c> in the directory shared by the replicas, taken without waiting; a replica that finds
/// it held skips its pass, the other one is writing the same catalogue.
/// </summary>
public sealed class CatalogueProjectionLock
{
    private const string FileName = "projection.lock";

    private readonly string file;

    /// <param name="directory">The folder shared by the replicas (<c>foundry.decisions.directory</c>).</param>
    public CatalogueProjectionLock(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        file = Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, FileName);
    }

    /// <summary>Runs the pass alone, and tells whether it ran: false when another replica holds the lock.</summary>
    public bool Alone(Action pass)
    {
        ArgumentNullException.ThrowIfNull(pass);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if (!StoreFiles.InProcess(file).TryEnter())
        {
            return false;
        }

        try
        {
            return RunUnderFileLock(pass);
        }
        finally
        {
            StoreFiles.InProcess(file).Exit();
        }
    }

    private bool RunUnderFileLock(Action pass)
    {
        StoreFiles.RefuseLinks(file);
        FileStream exclusive;
        try
        {
            exclusive = StoreFiles.Open(file, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, TimeSpan.Zero);
        }
        catch (IOException)
        {
            // Another replica holds it.
            return false;
        }

        using (exclusive)
        {
            pass();
        }

        return true;
    }
}
