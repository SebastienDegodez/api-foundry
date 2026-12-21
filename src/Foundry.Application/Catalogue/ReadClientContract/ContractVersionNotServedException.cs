using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the catalogue holds the API but Microcks holds no text of the version asked, so it no longer serves it
/// (FR-405, EP-004-S04 Q1).
/// </summary>
public sealed class ContractVersionNotServedException(ApiName api, ApiVersion version) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ContractVersionNotServed";

    public ApiName Api { get; } = api;

    public ApiVersion Version { get; } = version;
}
