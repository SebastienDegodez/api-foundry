using System.Text;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// A small team file read as untrusted text (§11 Isolation): only when it is a regular file with content (not a symbolic
/// link, a folder, a named pipe or a device, which report no length) of at most a given number of bytes, read up to one
/// byte past that bound, decoded as strict UTF-8, within <see cref="Patience"/>: a file swapped for a named pipe between
/// its check and its opening never holds the request, it reads as none. Anything else reads as none, never an exception.
/// </summary>
internal static class PatientFile
{
    /// <summary>How long a read may take before the file reads as none.</summary>
    internal static readonly TimeSpan Patience = TimeSpan.FromSeconds(2);

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>The file's text, as the class says; none otherwise.</summary>
    public static string? Text(string path, int largest)
    {
        try
        {
            var file = new FileInfo(path);
            if (file.LinkTarget is not null || !file.Exists || file.Length is 0 || file.Length > largest)
            {
                return null;
            }

            var reading = Task.Run(() => Read(file.FullName, largest));
            return reading.Wait(Patience) ? reading.Result : null;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? Read(string path, int largest)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var bytes = new byte[largest + 1];
            var read = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
            return read > largest ? null : StrictUtf8.GetString(bytes, 0, read);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            return null;
        }
    }
}
