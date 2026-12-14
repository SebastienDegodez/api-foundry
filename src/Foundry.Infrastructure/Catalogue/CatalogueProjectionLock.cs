using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// One replica projects the catalogue at a time (FR-101): a pass runs under the exclusive lock of
/// <c>.catalogue/projection.lock</c> in the directory shared by the replicas, taken without waiting; a replica that finds
/// it held skips its pass, the other one is writing the same catalogue. When one replica alone writes the state (the
/// <c>sqlite</c> storage mode, PRD of the portal §12), <see cref="OneReplica"/> is a lock of the process only, with no file.
/// </summary>
public sealed class CatalogueProjectionLock : IDisposable
{
    private const string FileName = "projection.lock";

    private readonly string? file;
    private readonly SemaphoreSlim process = new(1, 1);

    /// <param name="directory">The folder shared by the replicas (<c>foundry.decisions.directory</c>).</param>
    public CatalogueProjectionLock(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        file = Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, FileName);
    }

    private CatalogueProjectionLock()
    {
    }

    /// <summary>The lock of an instance whose state one replica alone writes: a pass of another thread is skipped, no file is touched.</summary>
    public static CatalogueProjectionLock OneReplica() => new();

    public void Dispose() => process.Dispose();

    /// <summary>Runs the pass alone, and tells whether it ran: false when another pass, of this replica or another one, holds the lock.</summary>
    public bool Alone(Action pass)
    {
        ArgumentNullException.ThrowIfNull(pass);
        if (file is null)
        {
            return TryInGate(process, () =>
            {
                pass();
                return true;
            });
        }

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        return TryInGate(StoreFiles.InProcess(file), () => RunUnderFileLock(file, pass));
    }

    /// <summary>
    /// The asynchronous form of <see cref="Alone"/>: the same rule, a pass that finds the lock held is skipped, never waited
    /// for, and the file lock is taken asynchronously. The gate of the process is a semaphore, held across the awaits of the
    /// pass; the token cancels the taking of the lock and is the one the pass runs with.
    /// </summary>
    public async Task<bool> AloneAsync(Func<CancellationToken, Task> pass, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pass);
        if (file is null)
        {
            return await TryInGateAsync(process, async () =>
            {
                await pass(cancellationToken);
                return true;
            }, cancellationToken);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        return await TryInGateAsync(StoreFiles.InProcess(file), () => RunUnderFileLockAsync(file, pass, cancellationToken), cancellationToken);
    }

    private static bool TryInGate(SemaphoreSlim gate, Func<bool> pass)
    {
        if (!gate.Wait(0))
        {
            return false;
        }

        try
        {
            return pass();
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task<bool> TryInGateAsync(SemaphoreSlim gate, Func<Task<bool>> pass, CancellationToken cancellationToken)
    {
        if (!await gate.WaitAsync(0, cancellationToken))
        {
            return false;
        }

        try
        {
            return await pass();
        }
        finally
        {
            gate.Release();
        }
    }

    private static bool RunUnderFileLock(string file, Action pass)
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

    private static async Task<bool> RunUnderFileLockAsync(string file, Func<CancellationToken, Task> pass, CancellationToken cancellationToken)
    {
        StoreFiles.RefuseLinks(file);
        FileStream exclusive;
        try
        {
            exclusive = await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, cancellationToken, TimeSpan.Zero);
        }
        catch (IOException)
        {
            // Another replica holds it.
            return false;
        }

        await using (exclusive)
        {
            await pass(cancellationToken);
        }

        return true;
    }
}
