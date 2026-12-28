using System.Buffers.Binary;
using System.Text;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The calls asked with an idempotency key in the folder the replicas share (file mode): one file
/// <c>.repeatable-calls/&lt;id&gt;</c> per key, the end of its time (milliseconds since 1970, 8 bytes) then its document, written
/// beside it then moved in place. The writers of every replica pass one at a time, by a lock file, so that one call alone takes a key; a
/// start deletes the files past their time.
/// </summary>
internal sealed class FileRepeatableCalls(string decisionsDirectory, TimeProvider clock) : IRepeatableCallRepository
{
    private const int EndLength = sizeof(long);
    private const string Lock = "lock";

    private readonly string folder = Path.Combine(decisionsDirectory, ".repeatable-calls");

    public async Task<RepeatableCall?> FindAsync(RepeatableCallId id, CancellationToken cancellationToken)
    {
        try
        {
            StoreFiles.RefuseLinks(FileOf(id));
            var content = await File.ReadAllBytesAsync(FileOf(id), cancellationToken);
            return EndOf(content) > Now() ? RepeatableCallDocument.Read(id, Encoding.UTF8.GetString(content.AsSpan(EndLength))) : null;
        }
        catch (Exception none) when (none is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    public async Task AddAsync(RepeatableCall repeatable, DateTimeOffset until, CancellationToken cancellationToken)
    {
        await using var alone = await AloneAsync(cancellationToken);
        ForgetEnded();
        var file = FileOf(repeatable.Id);
        if (File.Exists(file))
        {
            throw new FirstCallRunningException();
        }

        await StoreFiles.ReplaceAsync(file, ContentOf(repeatable, until), cancellationToken);
    }

    public async Task SaveAsync(RepeatableCall repeatable, DateTimeOffset until, CancellationToken cancellationToken)
    {
        await using var alone = await AloneAsync(cancellationToken);
        await StoreFiles.ReplaceAsync(FileOf(repeatable.Id), ContentOf(repeatable, until), cancellationToken);
    }

    public async Task RemoveAsync(RepeatableCallId id, CancellationToken cancellationToken)
    {
        await using var alone = await AloneAsync(cancellationToken);
        File.Delete(FileOf(id));
    }

    /// <summary>Lets one writer in at a time, on every replica, until it is disposed of.</summary>
    private Task<FileStream> AloneAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(folder);
        return StoreFiles.OpenAsync(Path.Combine(folder, Lock), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
    }

    private static byte[] ContentOf(RepeatableCall call, DateTimeOffset until)
    {
        var document = Encoding.UTF8.GetBytes(RepeatableCallDocument.TextOf(call));
        var content = new byte[EndLength + document.Length];
        BinaryPrimitives.WriteInt64BigEndian(content, until.ToUnixTimeMilliseconds());
        document.CopyTo(content, EndLength);
        return content;
    }

    private static long EndOf(ReadOnlySpan<byte> content) => content.Length < EndLength ? 0 : BinaryPrimitives.ReadInt64BigEndian(content);

    /// <summary>Deletes the files past their time, and those a writer left unfinished when it stopped: no other one writes meanwhile.</summary>
    private void ForgetEnded()
    {
        foreach (var file in Directory.GetFiles(folder).Where(file => Path.GetFileName(file) != Lock && (Path.HasExtension(file) || HasEnded(file))))
        {
            File.Delete(file);
        }
    }

    private bool HasEnded(string file)
    {
        var end = new byte[EndLength];
        using var stream = File.OpenRead(file);
        return EndOf(end.AsSpan(0, stream.ReadAtLeast(end, EndLength, throwOnEndOfStream: false))) <= Now();
    }

    private long Now() => clock.GetUtcNow().ToUnixTimeMilliseconds();

    private string FileOf(RepeatableCallId id) => Path.Combine(folder, id.Value);
}
