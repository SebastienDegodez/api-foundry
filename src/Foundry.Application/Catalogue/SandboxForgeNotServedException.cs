using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the instance does not serve sandbox repositories on this forge: it has no access to it, or none is written for it yet, as on Azure DevOps (FR-604).</summary>
public sealed class SandboxForgeNotServedException(Forge forge) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SandboxForgeNotServed";

    public Forge Forge { get; } = forge;
}
