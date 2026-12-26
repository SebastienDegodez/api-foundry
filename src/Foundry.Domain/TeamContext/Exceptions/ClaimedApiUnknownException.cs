using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: the catalogue holds no API of this name to claim: none with a contract, or a private one, which the person is not told of (A5.2).</summary>
public sealed class ClaimedApiUnknownException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClaimedApiUnknown";

    public ApiName Api { get; } = api;
}
