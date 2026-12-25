using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the forge of the sandbox repository does not answer, or answered a failure: nothing is recorded (FR-604).</summary>
public sealed class SandboxForgeUnavailableException(Forge forge, Exception? cause = null) : Exception(Reason, cause)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SandboxForgeUnavailable";

    public Forge Forge { get; } = forge;
}
