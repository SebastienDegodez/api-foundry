using System.Collections.Concurrent;
using System.Globalization;
using Foundry.Application.Shared;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// What the stores of <c>foundry.decisions.directory</c> share: the file of a team space (never through a link), one
/// <see cref="InProcess"/> gate per file in the process (shared by the synchronous and the asynchronous paths, which exclude each other),
/// the file locks other replicas honour, and instants written in
/// ISO-8601, UTC, the fraction only when there is one (<c>2026-12-04T10:00:00Z</c>,
/// <c>2026-12-05T09:30:00.123Z</c>).
/// </summary>
internal static class StoreFiles
{
    /// <summary>How long an access waits for the lock another replica holds before giving up.</summary>
    internal static readonly TimeSpan LockPatience = WriteBudget.StoreLockPatience;

    private const string InstantFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'";

    // One gate per file for the whole process, so that two stores on one directory serialise too. A semaphore, not a Lock:
    // the asynchronous paths hold it across an await, which a thread-bound lock forbids. It is not reentrant: a path that
    // holds the gate of a file never asks for it again.
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> InProcessGates = new(StringComparer.Ordinal);

    /// <summary>The gate of this file in the process: one holder at a time, synchronous or asynchronous.</summary>
    internal static SemaphoreSlim InProcess(string file) => InProcessGates.GetOrAdd(file, _ => new SemaphoreSlim(1, 1));

    /// <summary>
    /// Drops the gate of a file once the file is purged. The <see cref="FileShare.None"/> lock file is the real exclusion, so a
    /// waiter still holding the old semaphore only contends on the lock file.
    /// </summary>
    internal static void Forget(string file) => InProcessGates.TryRemove(file, out _);

    /// <summary>
    /// Opens the file with this share, waiting while another replica holds a lock that excludes it (<see cref="FileShare.None"/>
    /// is an exclusive lock, any other share a shared one), up to the patience (<see cref="LockPatience"/> by default); a
    /// missing file or folder is told at once.
    /// </summary>
    internal static FileStream Open(string file, FileMode mode, FileAccess access, FileShare share, TimeSpan? patience = null)
    {
        RefuseLinks(file);
        var giveUp = DateTime.UtcNow + (patience ?? LockPatience);
        while (true)
        {
            try
            {
                return new FileStream(file, mode, access, share);
            }
            catch (IOException busy) when (busy is not FileNotFoundException and not DirectoryNotFoundException && DateTime.UtcNow < giveUp)
            {
                Thread.Sleep(5);
            }
        }
    }

    /// <summary>
    /// The asynchronous form of <see cref="Open"/>: the same share and patience, the wait for another replica is an
    /// asynchronous delay that honours the token, and the stream reads and writes asynchronously.
    /// </summary>
    internal static async Task<FileStream> OpenAsync(string file, FileMode mode, FileAccess access, FileShare share, CancellationToken token, TimeSpan? patience = null)
    {
        RefuseLinks(file);
        var giveUp = DateTime.UtcNow + (patience ?? LockPatience);
        while (true)
        {
            try
            {
                return new FileStream(file, mode, access, share, bufferSize: 4096, useAsync: true);
            }
            catch (IOException busy) when (busy is not FileNotFoundException and not DirectoryNotFoundException && DateTime.UtcNow < giveUp)
            {
                await Task.Delay(5, token);
            }
        }
    }

    /// <summary>A file of a team space read or written through a link could be outside the store: refused.</summary>
    internal static void RefuseLinks(string file)
    {
        var team = Path.GetDirectoryName(file)!;
        if (IsLink(team) || IsLink(file))
        {
            // Stryker disable once String : exception message, read by no behaviour (Sebastien, 2026-12-06)
            throw new IOException("The store refuses a link: " + file);
        }
    }

    /// <summary>
    /// Writes the next content beside the file and moves it in place: a reader sees the former or the next file whole. The
    /// next content goes to a temporary file of a random name, created exclusively (never through a link planted at a name
    /// to guess), deleted when anything fails; a crash leaves at most that one behind.
    /// </summary>
    internal static void Replace(string file, byte[] content)
    {
        // A name nobody can have planted, created exclusively (O_EXCL: it never follows a link nor reuses a file).
        var written = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(written, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(content);
                stream.Flush(flushToDisk: true);
            }

            File.Move(written, file, overwrite: true);
        }
        finally
        {
            File.Delete(written);
        }
    }

    /// <summary>
    /// The asynchronous form of <see cref="Replace"/>: the next content is written asynchronously to the temporary file, then
    /// moved in place. The move and the deletion have no asynchronous form in .NET; the flush to the disk keeps its
    /// synchronous call, as <see cref="FileStream.Flush(bool)"/> is the only one that forces the content to the disk.
    /// </summary>
    internal static async Task ReplaceAsync(string file, byte[] content, CancellationToken token)
    {
        var written = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(written, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true))
            {
                await stream.WriteAsync(content, token);
                await stream.FlushAsync(token);
                stream.Flush(flushToDisk: true);
            }

            File.Move(written, file, overwrite: true);
        }
        finally
        {
            File.Delete(written);
        }
    }

    /// <summary>
    /// Whether the path is, once its links are followed, an existing regular file (with content when <paramref name="withContent"/>),
    /// told without opening it: opening a named pipe waits for a writer, and a device or a pipe held by a writer never ends.
    /// .NET reports a pipe, a device and a regular file alike except by length: a pipe, a device and a socket have none
    /// (<c>st_size</c> 0 on macOS and Linux, even for a pipe holding bytes), a folder is no file, a regular file keeping a key
    /// or a document always has one.
    /// </summary>
    internal static bool IsRegularFile(string path, bool withContent = true)
    {
        try
        {
            var link = new FileInfo(path);
            var target = link.LinkTarget is null ? link : link.ResolveLinkTarget(returnFinalTarget: true);
            var file = target is null ? null : new FileInfo(target.FullName);
            return file is { Exists: true } && (!withContent || file.Length > 0);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    internal static string InstantText(DateTimeOffset instant) =>
        instant.UtcDateTime.ToString(InstantFormat, CultureInfo.InvariantCulture);

    /// <summary>An instant in UTC as <see cref="InstantText"/> writes it; refused with <see cref="FormatException"/> otherwise.</summary>
    internal static DateTimeOffset Instant(string text) =>
        DateTimeOffset.ParseExact(text, InstantFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    /// <summary>The constant name of a kebab identifier: <c>error-responses</c> is <c>ERROR_RESPONSES</c>.</summary>
    internal static string ConstantName(string identifier) => identifier.ToUpperInvariant().Replace('-', '_');

    /// <summary>The value whose identifier has this constant name; refused with <see cref="FormatException"/> otherwise.</summary>
    // Stryker disable once String : exception message, the line is skipped and the text only goes to the log (Sebastien, 2026-12-06)
    internal static T Named<T>(string? name, IEnumerable<T> values, Func<T, string> identifier) =>
        values.FirstOrDefault(value => ConstantName(identifier(value)) == name)
        ?? throw new FormatException("Unknown " + typeof(T).Name + ": " + name);

    /// <summary>Where a store tells what it skipped by default: a warning on the standard error, for the operator.</summary>
    // Stryker disable once all : operator log, read by no behaviour (Sebastien, 2026-12-06)
    internal static void Warn(string message) => Console.Error.WriteLine("WARNING " + message);

    internal static bool IsFatal(Exception error) => error is OutOfMemoryException or AccessViolationException;

    /// <summary>Whether the path is a link, to a file or to a folder (<see cref="FileSystemInfo.LinkTarget"/> reads either).</summary>
    internal static bool IsLink(string path) => new FileInfo(path).LinkTarget is not null;

    /// <summary>Whether the file is empty, or ends with a line break.</summary>
    internal static async Task<bool> EndsWithALineAsync(Stream stream, CancellationToken cancellationToken)
    {
        if (stream.Length == 0)
        {
            return true;
        }

        stream.Seek(-1, SeekOrigin.End);
        var last = new byte[1];
        await stream.ReadExactlyAsync(last, cancellationToken);
        return last[0] == (byte)'\n';
    }
}
