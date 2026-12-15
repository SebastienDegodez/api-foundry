using System.Text;
using System.Text.RegularExpressions;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The contract files the command line reads (<c>foundry audit --contract file</c>, E1.1) and the SARIF report it writes
/// (E1.19). Text is UTF-8: a byte that is not UTF-8 refuses the file, a byte order mark stays in the text. A file that
/// cannot be read or written is refused with <see cref="FileRefusedException"/>, whose message is the path as written.
/// </summary>
internal sealed partial class ContractFiles(string workingDirectory) : IContractFilesGateway
{
    private static readonly UTF8Encoding Strict = new(false, true);

    /// <summary>The path as written, normalized: repeated separators are one, a trailing one is dropped.</summary>
    public static string Displayed(string path)
    {
        var single = DoubleSeparators().Replace(path, "/");
        return single.Length > 1 && single.EndsWith('/') ? single[..^1] : single;
    }

    /// <summary>The contract file, named after its file name.</summary>
    public ContractDocument Read(string file)
    {
        try
        {
            var bytes = File.ReadAllBytes(Path.GetFullPath(file, workingDirectory));
            return new ContractDocument(Path.GetFileName(file), Strict.GetString(bytes));
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or DecoderFallbackException or ArgumentException or NotSupportedException)
        {
            throw new FileRefusedException(Displayed(file), unreadable);
        }
    }

    /// <summary>Writes the report as UTF-8 without a byte order mark.</summary>
    public void Write(string file, string text)
    {
        try
        {
            File.WriteAllText(Path.GetFullPath(file, workingDirectory), text, new UTF8Encoding(false));
        }
        catch (Exception unwritable) when (unwritable is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new FileRefusedException(Displayed(file), unwritable);
        }
    }

    string IContractFilesGateway.Displayed(string path) => Displayed(path);

    string IContractFilesGateway.LocationOf(string path) => ArtifactLocation.Of(path, workingDirectory);

    [GeneratedRegex("/{2,}")]
    private static partial Regex DoubleSeparators();
}
