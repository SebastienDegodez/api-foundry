using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>Refusal: the client of the repository is already generated at the version aimed at (FR-505), so there is nothing to migrate.</summary>
public sealed class ClientAlreadyAtVersionException(ApiIdentity api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientAlreadyAtVersion";

    public ApiIdentity Api { get; } = api;
}
