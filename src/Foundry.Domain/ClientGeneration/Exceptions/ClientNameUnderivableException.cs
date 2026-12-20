using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>The name of the API holds no letter nor digit: no name of a client derives from it (EP-004-S02 Q5).</summary>
public sealed class ClientNameUnderivableException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientNameUnderivable";

    public ApiName Api { get; } = api;
}
