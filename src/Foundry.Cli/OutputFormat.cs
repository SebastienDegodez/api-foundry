using Foundry.Application.Proposal;

namespace Foundry.Cli;

/// <summary>What <c>--out</c> writes: each checked file at its repository path, or their archive.</summary>
internal enum OutputFormat
{
    Files,
    Zip,
}

/// <summary>
/// Writes the checked files under the output directory, as <c>--out</c> asks: each file at its repository path, or their
/// archive <c>&lt;file-name stem&gt;-examples.zip</c>. Every path is checked before the first file is written. A file that
/// cannot be written, or a path that would leave the directory, is refused with <see cref="FileNotWritableException"/>.
/// Answers what it wrote, as absolute paths.
/// </summary>
internal sealed class DeliveryFiles(string directory)
{
    private readonly string root = Path.GetFullPath(directory).TrimEnd('/');

    public IReadOnlyList<string> Write(OutputFormat format, DeliveryExportViewModel export)
    {
        if (format == OutputFormat.Zip)
        {
            return [Save(Inside(export.ArchiveName.Value), export.Archive())];
        }
        var targets = export.Files.Select(file => (Target: Inside(file.Path), file.Content)).ToList();
        return [.. targets.Select(file => Save(file.Target, System.Text.Encoding.UTF8.GetBytes(file.Content)))];
    }

    /// <summary>Writes this text, in UTF-8, at this full path, its folder created; answers the path.</summary>
    public static string Save(string target, string text) => Save(target, System.Text.Encoding.UTF8.GetBytes(text));

    private static string Save(string target, byte[] content)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, content);
            return target;
        }
        catch (Exception unwritable) when (unwritable is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new FileNotWritableException(target, unwritable);
        }
    }

    /// <summary>The path under the directory; a path that would leave it is refused.</summary>
    private string Inside(string path)
    {
        var target = Path.GetFullPath(path, root);
        return target.StartsWith(root + "/", StringComparison.Ordinal)
            ? target
            : throw new FileNotWritableException(path, "outside the output directory");
    }
}

/// <summary>A file the command line cannot write, or a path that would leave the output directory: the message is the path as written.</summary>
#pragma warning disable CA1032 // Only the constructors with the path mean something.
internal sealed class FileNotWritableException : IOException
#pragma warning restore CA1032
{
    public FileNotWritableException(string path, Exception cause)
        : base(path, cause)
    {
    }

    public FileNotWritableException(string path, string reason)
        : base(path, new IOException(reason))
    {
    }
}
