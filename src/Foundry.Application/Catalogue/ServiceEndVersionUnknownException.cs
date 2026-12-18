using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the API has no comparison the last pass kept whose version in force is that version, so no date until which it
/// stays served to announce (FR-305).
/// </summary>
public sealed class ServiceEndVersionUnknownException(ApiName api, ApiVersion version) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ServiceEndVersionUnknown";

    public ApiName Api { get; } = api;

    public ApiVersion Version { get; } = version;
}
