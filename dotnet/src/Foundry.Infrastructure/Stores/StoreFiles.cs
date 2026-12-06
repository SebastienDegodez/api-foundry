using System.Collections.Concurrent;
using System.Globalization;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// What the stores of <c>foundry.decisions.directory</c> share: the file of a team space (never through a link), one
/// <see cref="Lock"/> per file in the process, the file locks other replicas honour, and instants written as Java's
/// <c>Instant.toString</c> wrote them (<c>2026-12-04T10:00:00Z</c>, <c>2026-12-05T09:30:00.123Z</c>).
/// </summary>
internal static class StoreFiles
{
    /// <summary>How long an access waits for the lock another replica holds before giving up.</summary>
    internal static readonly TimeSpan LockPatience = TimeSpan.FromSeconds(30);

    private const string InstantFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'";

    // One lock per file for the whole process, so that two stores on one directory serialise too.
    private static readonly ConcurrentDictionary<string, Lock> InProcessLocks = new(StringComparer.Ordinal);

    /// <summary>The lock of this file in the process.</summary>
    internal static Lock InProcess(string file) => InProcessLocks.GetOrAdd(file, _ => new Lock());

    /// <summary>
    /// Opens the file with this share, waiting while another replica holds a lock that excludes it (<see cref="FileShare.None"/>
    /// is an exclusive lock, any other share a shared one); a missing file or folder is told at once.
    /// </summary>
    internal static FileStream Open(string file, FileMode mode, FileAccess access, FileShare share)
    {
        RefuseLinks(file);
        var giveUp = DateTime.UtcNow + LockPatience;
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

    /// <summary>A file of a team space read or written through a link could be outside the store: refused.</summary>
    internal static void RefuseLinks(string file)
    {
        var team = Path.GetDirectoryName(file)!;
        if (IsLink(team) || IsLink(file))
        {
            throw new IOException("The store refuses a link: " + file);
        }
    }

    /// <summary>
    /// Writes the next content beside the file and moves it in place: a reader sees the former or the next file whole. The
    /// caller holds the file's lock, so one fixed temporary name is enough, and a crash leaves at most that one behind.
    /// </summary>
    internal static void Replace(string file, byte[] content)
    {
        var written = file + ".tmp";
        try
        {
            using (var stream = new FileStream(written, FileMode.Create, FileAccess.Write, FileShare.None))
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

    internal static string InstantText(DateTimeOffset instant) =>
        instant.UtcDateTime.ToString(InstantFormat, CultureInfo.InvariantCulture);

    /// <summary>An instant in UTC as <see cref="InstantText"/> writes it; refused with <see cref="FormatException"/> otherwise.</summary>
    internal static DateTimeOffset Instant(string text) =>
        DateTimeOffset.ParseExact(text, InstantFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    /// <summary>The Java constant name of a kebab identifier: <c>error-responses</c> is <c>ERROR_RESPONSES</c>.</summary>
    internal static string ConstantName(string identifier) => identifier.ToUpperInvariant().Replace('-', '_');

    /// <summary>The value whose identifier has this Java constant name; refused with <see cref="FormatException"/> otherwise.</summary>
    internal static T Named<T>(string? name, IEnumerable<T> values, Func<T, string> identifier) =>
        values.FirstOrDefault(value => ConstantName(identifier(value)) == name)
        ?? throw new FormatException("Unknown " + typeof(T).Name + ": " + name);

    internal static bool IsFatal(Exception error) => error is OutOfMemoryException or AccessViolationException;

    /// <summary>Whether the path is a link, to a file or to a folder.</summary>
    internal static bool IsLink(string path) =>
        new FileInfo(path).LinkTarget is not null || new DirectoryInfo(path).LinkTarget is not null;
}
