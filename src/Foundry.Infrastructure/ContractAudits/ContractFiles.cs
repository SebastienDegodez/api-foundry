using System.Text;
using System.Text.RegularExpressions;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The contract files the command line reads (<c>foundry audit --contract file</c>, E1.1) and the SARIF report it writes
/// (E1.19). Text is UTF-8: a byte that is not UTF-8 refuses the file, a byte order mark stays in the text. A file that
/// cannot be read or written is refused with <see cref="FileRefusedException"/>, whose message is the path as written.
/// </summary>
internal static partial class ContractFiles
{
    private const int BufferBytes = 4096;

    private static readonly UTF8Encoding Strict = new(false, true);

    /// <summary>The path as written, normalized: repeated separators are one, a trailing one is dropped.</summary>
    public static string Displayed(string path)
    {
        var single = DoubleSeparators().Replace(path, "/");
        return single.Length > 1 && single.EndsWith('/') ? single[..^1] : single;
    }

    /// <summary>The contract file, named after its file name.</summary>
    public static async Task<ContractDocument> ReadAsync(string workingDirectory, string file, CancellationToken cancellationToken)
    {
        try
        {
            var bytes = await File.ReadAllBytesAsync(Path.GetFullPath(file, workingDirectory), cancellationToken);
            return new ContractDocument(Path.GetFileName(file), Strict.GetString(bytes));
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or DecoderFallbackException or ArgumentException or NotSupportedException)
        {
            throw new FileRefusedException(Displayed(file), unreadable);
        }
    }

    /// <summary>Gives the report the file to write itself into; a command already cancelled leaves the file as it was.</summary>
    public static async Task WriteAsync(string workingDirectory, string file, Func<Stream, Task> report, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await using var destination = new FileStream(Path.GetFullPath(file, workingDirectory), FileMode.Create, FileAccess.Write, FileShare.Read, BufferBytes, useAsync: true);
            await report(destination);
        }
        catch (Exception unwritable) when (unwritable is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new FileRefusedException(Displayed(file), unwritable);
        }
    }

    [GeneratedRegex("/{2,}")]
    private static partial Regex DoubleSeparators();
}
