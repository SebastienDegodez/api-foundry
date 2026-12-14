using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// A small team file read as untrusted text (§11 Isolation): read up to one byte past a given number of bytes, decoded as
/// strict UTF-8, only when it holds between one byte and that bound. On Linux and macOS the file is opened once by the
/// C library with <c>O_NOFOLLOW</c> and <c>O_NONBLOCK</c>: a symbolic link is never followed, even one swapped in after a
/// check, and a named pipe or a device never holds the request (it reads nothing, or fails, at once). Elsewhere (not a
/// deployment target) a symbolic link, a folder or a file reporting no length is refused before it is opened. Anything
/// else reads as none, never an exception.
/// </summary>
internal static partial class PatientFile
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>The flags of <c>open(2)</c>, or none where the C library is not called.</summary>
    private static readonly int? OpenFlags = Flags();

    /// <summary>The file's text, as the class says; none otherwise.</summary>
    public static string? Text(string path, int largest)
    {
        try
        {
            using var handle = OpenFlags is { } flags ? Opened(path, flags) : Checked(path, largest);
            return handle is null ? null : Read(handle, largest);
        }
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException)
        {
            return null;
        }
    }

    /// <summary>
    /// The async twin of <see cref="Text"/>: the same text under the same rules, the bytes read without blocking. A
    /// cancelled read is not a failure: its token reaches the caller.
    /// </summary>
    public static async Task<string?> TextAsync(string path, int largest, CancellationToken cancellationToken)
    {
        try
        {
            using var handle = OpenFlags is { } flags ? Opened(path, flags) : Checked(path, largest);
            return handle is null ? null : await ReadAsync(handle, largest, cancellationToken);
        }
        catch (Exception unreadable) when (unreadable is not (OutOfMemoryException or OperationCanceledException))
        {
            return null;
        }
    }

    private static SafeFileHandle? Opened(string path, int flags)
    {
        var descriptor = Open(path, flags);
        return descriptor < 0 ? null : new SafeFileHandle(descriptor, ownsHandle: true);
    }

    private static SafeFileHandle? Checked(string path, int largest)
    {
        var file = new FileInfo(path);
        return file.LinkTarget is not null || !file.Exists || file.Length is 0 || file.Length > largest
            ? null
            : File.OpenHandle(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    }

    private static async Task<string?> ReadAsync(SafeFileHandle handle, int largest, CancellationToken cancellationToken)
    {
        var bytes = new byte[largest + 1];
        var read = 0;
        int last;
        do
        {
            last = await RandomAccess.ReadAsync(handle, bytes.AsMemory(read), read, cancellationToken);
            read += last;
        }
        while (last > 0 && read < bytes.Length);

        return read is 0 || read > largest ? null : StrictUtf8.GetString(bytes, 0, read);
    }

    private static string? Read(SafeFileHandle handle, int largest)
    {
        var bytes = new byte[largest + 1];
        var read = 0;
        int last;
        do
        {
            last = RandomAccess.Read(handle, bytes.AsSpan(read), read);
            read += last;
        }
        while (last > 0 && read < bytes.Length);

        return read is 0 || read > largest ? null : StrictUtf8.GetString(bytes, 0, read);
    }

    /// <summary>
    /// <c>O_RDONLY | O_NONBLOCK | O_NOFOLLOW | O_CLOEXEC</c>: Linux's asm-generic values (O_NOFOLLOW is 0x8000 on ARM),
    /// macOS's from <c>sys/fcntl.h</c>.
    /// </summary>
    private static int? Flags()
    {
        if (OperatingSystem.IsMacOS())
        {
            return 0x4 | 0x100 | 0x1000000;
        }

        if (!OperatingSystem.IsLinux())
        {
            return null;
        }

        return RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.Arm64 or Architecture.Arm => 0x800 | 0x8000 | 0x80000,
            Architecture.X64 or Architecture.X86 or Architecture.RiscV64 or Architecture.LoongArch64 => 0x800 | 0x20000 | 0x80000,
            _ => null,
        };
    }

    [LibraryImport("libc", EntryPoint = "open", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
    private static partial int Open(string path, int flags);
}
