namespace Foundry.Api.Shared;

/// <summary>
/// Refusal of a request that names no contract file in its multipart field <c>contract</c>: a bad request, never a server
/// error.
/// </summary>
internal sealed class ContractFileMissingException() : Exception(Reason)
{
    public const string Reason = "ContractFileMissing";
}
