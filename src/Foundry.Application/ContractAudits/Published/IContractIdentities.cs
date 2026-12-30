namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (FR-301): what a contract text is, as plain records (its API, its
/// version, the print of its shape and its operations). Synchronous while the downstream port it serves is. Implemented by
/// ContractIdentities.
/// </summary>
public interface IContractIdentities
{
    /// <summary>
    /// None when the text is neither an OpenAPI 3.x nor an AsyncAPI document, or is an OpenAPI one beyond the bounds of the shape. An
    /// AsyncAPI one beyond them is known by the print of its text: its comparison is then unavailable, and said so.
    /// </summary>
    IdentifiedContract? Identify(string content);

    /// <summary>The full names of the gRPC services these <c>.proto</c> files declare, even in a file that cannot be read further.</summary>
    IReadOnlyList<string> GrpcServices(IReadOnlyList<GrpcContractFile> files);

    /// <summary>
    /// The contract of a gRPC service once these files are changed, as one text to identify and to compare; none when they change nothing of
    /// it. Its file is the one that declares the service, else the one of the same names in its package, from which the service is gone.
    /// </summary>
    string? GrpcProposal(GrpcContractChange change);
}
