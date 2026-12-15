using Foundry.Domain.Design;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Port: the contract files the command line reads and the report it writes (E1.1, E1.19). A file that cannot be read or
/// written is refused with an <see cref="IOException"/> whose message is the path as written.
/// </summary>
public interface IContractFilesGateway
{
    /// <summary>The contract file, named after its file name.</summary>
    ContractDocument Read(string file);

    /// <summary>Writes the report as UTF-8 without a byte order mark.</summary>
    void Write(string file, string text);

    /// <summary>The path as written, normalized: repeated separators are one, a trailing one is dropped.</summary>
    string Displayed(string path);

    /// <summary>Where the SARIF report locates the contract file: relative to the working directory, or a <c>file:</c> URI outside it.</summary>
    string LocationOf(string path);
}
