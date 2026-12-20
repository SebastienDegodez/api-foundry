using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Distributed;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The sessions of the browser in the folder of the decisions every replica shares (file mode): one file
/// <c>.browser-session/sessions/&lt;SHA-256 of the id&gt;</c> per session, its end (milliseconds since 1970, 8 bytes) then
/// its ticket, written beside it then moved in place. An ended session reads as none; keeping a session deletes the files
/// of the sessions that ended.
/// </summary>
internal sealed class FileBrowserSessions(string decisionsDirectory, TimeProvider clock) : IDistributedCache
{
    private const int EndLength = sizeof(long);

    private readonly string folder = Path.Combine(decisionsDirectory, ".browser-session", "sessions");

    public byte[]? Get(string key)
    {
        var file = FileOf(key);
        if (!File.Exists(file))
        {
            return null;
        }

        var content = File.ReadAllBytes(file);
        return EndOf(content) > clock.GetUtcNow().ToUnixTimeMilliseconds() ? content[EndLength..] : null;
    }

    public Task<byte[]?> GetAsync(string key, CancellationToken token) => Task.FromResult(Get(key));

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
    {
        ArgumentNullException.ThrowIfNull(value);
        var end = BrowserSessionEnd.Of(options, clock).ToUnixTimeMilliseconds();
        Directory.CreateDirectory(folder);
        ForgetEnded();
        var content = new byte[EndLength + value.Length];
        BinaryPrimitives.WriteInt64BigEndian(content, end);
        value.CopyTo(content, EndLength);
        var file = FileOf(key);
        var written = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllBytes(written, content);
        File.Move(written, file, overwrite: true);
    }

    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token)
    {
        Set(key, value, options);
        return Task.CompletedTask;
    }

    /// <summary>Nothing to do: the cookie handler keeps the session again, with its new end, at each renewal.</summary>
    public void Refresh(string key)
    {
    }

    public Task RefreshAsync(string key, CancellationToken token) => Task.CompletedTask;

    public void Remove(string key) => File.Delete(FileOf(key));

    public Task RemoveAsync(string key, CancellationToken token)
    {
        Remove(key);
        return Task.CompletedTask;
    }

    private static long EndOf(byte[] content) => content.Length < EndLength ? 0 : BinaryPrimitives.ReadInt64BigEndian(content);

    private void ForgetEnded()
    {
        var now = clock.GetUtcNow().ToUnixTimeMilliseconds();
        var end = new byte[EndLength];
        foreach (var file in Directory.GetFiles(folder).Where(file => !file.EndsWith(".tmp", StringComparison.Ordinal)))
        {
            bool ended;
            using (var stream = File.OpenRead(file))
            {
                ended = stream.Read(end) < EndLength || BinaryPrimitives.ReadInt64BigEndian(end) <= now;
            }

            if (ended)
            {
                File.Delete(file);
            }
        }
    }

    private string FileOf(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        return Path.Combine(folder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key))));
    }
}
