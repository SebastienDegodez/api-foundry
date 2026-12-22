using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: the API is not a REST API, the only kind the command line calls (FR-501, FR-502).</summary>
public sealed class ProtocolNotCallableException(ApiName api, ApiProtocol protocol) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ProtocolNotCallable";

    public ApiName Api { get; } = api;

    public ApiProtocol Protocol { get; } = protocol;
}
