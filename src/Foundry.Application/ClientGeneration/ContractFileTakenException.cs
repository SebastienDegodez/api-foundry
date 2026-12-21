namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: the file the contract is handed to Kiota in, <c>src/Generated/AcmePayments-2.3.0.openapi.yaml</c>, already
/// exists in the repository, or is a link (FR-405, EP-004-S04): Foundry never overwrites nor removes a file it did not write,
/// so Kiota does not run and nothing is written.
/// </summary>
public sealed class ContractFileTakenException(string file) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ContractFileTaken";

    /// <summary>The file, relative to the root of the repository.</summary>
    public string File { get; } = file;
}
