using System.Runtime.InteropServices;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The two questions Java's <c>java.nio.file</c> answers that <c>System.IO</c> does not: <c>Files.isRegularFile</c>
/// (<c>File.Exists</c> is also true for a named pipe, a device or a dangling link, and reading a named pipe blocks) and
/// <c>Path.toRealPath</c> (every link of the path resolved, <c>File.ResolveLinkTarget</c> resolves only the last name).
/// On Linux and macOS both ask the runtime's own native library (<c>libSystem.Native</c>, linked into a Native AOT
/// executable): <c>stat</c> and <c>realpath</c>, as the JDK does. Foundry declares no Windows target: there, where
/// <c>System.IO</c> has no such answer (<c>File.ResolveLinkTarget</c> resolves the last name only), both refuse with
/// <see cref="PlatformNotSupportedException"/> rather than answer a weaker isolation check.
/// </summary>
internal static partial class TeamFiles
{
    private const string SystemNative = "libSystem.Native";
    private const int FileTypeMask = 0xF000;
    private const int RegularFile = 0x8000;

    /// <summary><c>Files.isRegularFile</c>: a regular file, links followed.</summary>
    public static bool IsRegularFile(string path)
    {
        RequireUnix();
        // The runtime's FileStatus: Flags then Mode (S_IFMT bits as on Linux); the buffer is larger than the structure.
        var status = new byte[512];
        return Stat(path, status) == 0 && (BitConverter.ToInt32(status, sizeof(int)) & FileTypeMask) == RegularFile;
    }

    /// <summary><c>Path.toRealPath</c>: the absolute path, every link resolved; refused with <see cref="IOException"/> when it does not exist.</summary>
    public static string RealPath(string path)
    {
        RequireUnix();
        return NativeRealPath(path) ?? throw new FileNotFoundException(null, path);
    }

    /// <summary><c>Path.startsWith(Path)</c>: name by name, so <c>/a/team-2</c> does not start with <c>/a/team</c>.</summary>
    public static bool StartsWith(string path, string directory) =>
        path == directory || path.StartsWith(Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    private static void RequireUnix()
    {
        if (OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Team folders are read on Linux and macOS only");
        }
    }

    [LibraryImport(SystemNative, EntryPoint = "SystemNative_Stat", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Stat(string path, [Out] byte[] status);

    [LibraryImport(SystemNative, EntryPoint = "SystemNative_RealPath", StringMarshalling = StringMarshalling.Utf8)]
    private static partial string? NativeRealPath(string path);
}
