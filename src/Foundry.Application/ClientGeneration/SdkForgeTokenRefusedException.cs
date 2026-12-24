using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: the forge does not take the token of Foundry's identity at all (EP-007): expired, revoked, or without the scope that
/// reads code. It says nothing of the rights of the identity, so none is told as missing; nothing is recorded.
/// </summary>
public sealed class SdkForgeTokenRefusedException(Forge forge) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkForgeTokenRefused";

    public Forge Forge { get; } = forge;
}
